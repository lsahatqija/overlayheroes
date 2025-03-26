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
        EventBus.Subscribe(GameEvent.HeroHealed, ShowHealingNumber);
    }

    void ShowDamageNumber(object parameter)
    {
        DamageInfo damageInfo = parameter as DamageInfo;
        if (damageInfo == null)
            return;

        GameObject _damageNumber = Instantiate(_damageNumberPrefab, damageInfo.Target.transform.position + Vector3.up * heightOffset * GameManager.Instance.ActorSize, Quaternion.identity);
        StartCoroutine(NumberFXAndFade(_damageNumber, new NumberInfo { Number = damageInfo.DamageAmount, numberType = damageInfo.DamageType }));
    }

    void ShowHealingNumber(object parameter)
    {
        HealInfo healInfo = parameter as HealInfo;
        if (healInfo == null)
            return;
        GameObject _damageNumber = Instantiate(_damageNumberPrefab, healInfo.Target.transform.position + Vector3.up * heightOffset * GameManager.Instance.ActorSize, Quaternion.identity);
        StartCoroutine(NumberFXAndFade(_damageNumber, new NumberInfo { Number = healInfo.HealAmount, numberType = DamageType.Holy }));
    }

    IEnumerator NumberFXAndFade(GameObject _damageNumber, NumberInfo numberInfo)
    {
        _damageNumber.GetComponent<TextMeshPro>().SetText(ProcessNumber(numberInfo.Number));
        Color numberColor = Color.white;
        switch (numberInfo.numberType)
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

        TextMeshPro text = _damageNumber.GetComponent<TextMeshPro>();
        while (text.color.a > 0)
        {
            text.color -= new Color(0, 0, 0, 1) * Time.deltaTime * 3f;
            yield return null;
        }

        Destroy(_damageNumber);
    }

    private string ProcessNumber(float number)
    {
        if (number < 1000)
            return number.ToString("F0");

        float divdNumber = number / 1000;
        if (divdNumber < 1000)
            return divdNumber.ToString("F1") + "K";

        divdNumber /= 1000;
        if (divdNumber < 1000)
            return divdNumber.ToString("F1") + "M";

        divdNumber /= 1000;
        if (divdNumber < 1000)
            return divdNumber.ToString("F1") + "B";

        return number.ToString("F0");
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe(GameEvent.EnemyDamaged, ShowDamageNumber);
        EventBus.Unsubscribe(GameEvent.HeroDamaged, ShowDamageNumber);
        EventBus.Unsubscribe(GameEvent.HeroHealed, ShowHealingNumber);
    }
}

class NumberInfo
{
    public float Number;
    public DamageType numberType;
}