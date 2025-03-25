using System.Collections;
using TMPro;
using UnityEngine;

public class DamageNumbersManager : MonoBehaviour
{
    #region Singleton
    public static DamageNumbersManager Instance;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    #endregion

    [SerializeField] GameObject _damageNumberPrefab;

    [SerializeField] Color _physicalDamageColor;
    [SerializeField] Color _magicDamageColor;
    [SerializeField] Color _healColor;

    [SerializeField] float timeOnScreen = 5f;
    [SerializeField] float numberSpeed = .2f;
    [SerializeField] float heightOffset = 1f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        InitializeDamageNumbers();
    }

    void InitializeDamageNumbers()
    {
        EventBus.Subscribe(GameEvent.EnemyDamaged, ShowDamageNumber);
        EventBus.Subscribe(GameEvent.HeroDamaged, ShowDamageNumber);
    }

    void ShowDamageNumber(object parameter)
    {
        DamageInfo damageInfo = parameter as DamageInfo;
        if (damageInfo == null)
            return;

        GameObject _damageNumber = Instantiate(_damageNumberPrefab, damageInfo.Target.transform.position + Vector3.up * heightOffset, Quaternion.identity);
        StartCoroutine(NumberFXAndFade(_damageNumber, damageInfo));
    }

    IEnumerator NumberFXAndFade(GameObject _damageNumber, DamageInfo damageInfo)
    {
        _damageNumber.GetComponent<TextMeshPro>().SetText(damageInfo.DamageAmount.ToString("F0"));
        Color numberColor = Color.white;
        switch (damageInfo.DamageType)
        {
            case DamageType.Physical:
                numberColor = _physicalDamageColor;
                break;
            case DamageType.Magic:
                numberColor = _magicDamageColor;
                break;
            default:
                numberColor = _healColor;
                break;
        }

        _damageNumber.GetComponent<TextMeshPro>().color = numberColor;

        float elapsedTime = 0f;
        while (elapsedTime < timeOnScreen)
        {
            elapsedTime += Time.deltaTime;
            _damageNumber.transform.position += new Vector3(0, 1) * numberSpeed * Time.deltaTime;
            yield return null;
        }

        yield return new WaitForSeconds(1f);
        Destroy(_damageNumber);
    }
}
