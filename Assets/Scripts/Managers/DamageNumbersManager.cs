using System.Collections;
using TMPro;
using UnityEngine;
using Sisus.Init;

public class DamageNumbersManager : MonoBehaviour<GameManager>
{
    #region Singleton
    public static DamageNumbersManager Instance;

    protected override void OnAwake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    #endregion


    GameManager m_GameManager;

    [SerializeField] GameObject _damageNumberPrefab;

    [SerializeField] Color _physicalDamageColor;
    [SerializeField] Color _magicDamageColor;
    [SerializeField] Color _healColor;
    [SerializeField] Color _missColor = Color.gray;
    [SerializeField] Color _freezeDamageColor = Color.cyan;
    [SerializeField] Color _poisonDamageColor = new Color(0.5f, 1f, 0f); // Light green
    [SerializeField] Color _curseDamageColor = new Color(0.5f, 0f, 0.5f); // Purple
    [SerializeField] Color _bleedDamageColor = new Color(1f, 0f, 0f); // Red

    [SerializeField] float timeOnScreen = 5f;
    [SerializeField] float numberSpeed = .2f;
    [SerializeField] float heightOffset = 1f;

    protected override void Init(GameManager gameManager)
    {
        m_GameManager = gameManager;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        InitializeDamageNumbers();
    }

    void InitializeDamageNumbers()
    {
        //EventBus.Subscribe(GameEvent.EnemyDamaged, ShowDamageNumber);
        //EventBus.Subscribe(GameEvent.HeroDamaged, ShowDamageNumber);
        EventBus.Subscribe(GameEvent.HeroHealed, ShowHealingNumber);
        EventBus.Subscribe(GameEvent.DamageEvent, ShowDamageNumber);
        EventBus.Subscribe(GameEvent.StatusEffectActivated, ShowStatusEffect);
    }

    void ShowDamageNumber(object parameter)
    {
        //DamageInfo damageInfo = parameter as DamageInfo;
        DamageObject damageObject = parameter as DamageObject;
        if (damageObject == null)
            return;

        GameObject _damageNumber = Instantiate(_damageNumberPrefab, damageObject.Target.transform.position + Vector3.up * heightOffset * m_GameManager.ActorSize, Quaternion.identity, transform);
        StartCoroutine(NumberFXAndFade(_damageNumber, new NumberInfo { Number = damageObject.DamageAmount, Crit = damageObject.Crit, Miss = damageObject.Miss, numberType = damageObject.DamageType }));
    }

    void ShowHealingNumber(object parameter)
    {
        HealInfo healInfo = parameter as HealInfo;
        if (healInfo == null)
            return;
        GameObject _damageNumber = Instantiate(_damageNumberPrefab, healInfo.Target.transform.position + Vector3.up * heightOffset * m_GameManager.ActorSize, Quaternion.identity, transform);
        StartCoroutine(NumberFXAndFade(_damageNumber, new NumberInfo { Number = healInfo.HealAmount, Crit = false, Miss = false, numberType = DamageType.Holy }));
    }

    IEnumerator NumberFXAndFade(GameObject _damageNumber, NumberInfo numberInfo)
    {
        // small horizontal position variation
        _damageNumber.transform.position += new Vector3(Random.Range(-.25f, .25f), 0, 0);

        _damageNumber.TryGetComponent(out TextMeshPro textMesh);
        if (textMesh == null)
        {
            Logging.Instance.Log("TextMeshPro component not found on the damage number prefab.");
            yield break;
        }

        string displayText = ProcessNumber(numberInfo.Number);
        textMesh.SetText(displayText);
        Color numberColor = Color.white;
        switch (numberInfo.numberType)
        {
            case DamageType.Physical:
                numberColor = _physicalDamageColor;
                break;
            case DamageType.Arcane:
                numberColor = _magicDamageColor;
                break;
            case DamageType.Poison:
                numberColor = _poisonDamageColor;
                break;
            case DamageType.Freeze:
                numberColor = _freezeDamageColor;
                break;
            case DamageType.Curse:
                numberColor = _curseDamageColor;
                break;
            case DamageType.Bleed:
                numberColor = _bleedDamageColor;
                break;
            default:
                numberColor = _healColor;
                break;
        }

        if (numberInfo.Miss)
        {
            textMesh.SetText("Dodge");
            numberColor = _missColor;
        }
        else if (numberInfo.Crit)
        {
            textMesh.SetText("<b>~"+displayText+"~</b>");
        }

        textMesh.color = numberColor;

        float elapsedTime = 0f;
        while (elapsedTime < timeOnScreen)
        {
            elapsedTime += Time.deltaTime;
            _damageNumber.transform.position += new Vector3(0, 1) * numberSpeed * Time.deltaTime;
            yield return null;
        }

        while (textMesh.color.a > 0)
        {
            textMesh.color -= new Color(0, 0, 0, 1) * Time.deltaTime * 3f;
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

    void ShowStatusEffect(object parameter)
    {
        StatusEffectInfo statusEffectInfo = parameter as StatusEffectInfo;
        if (statusEffectInfo == null)
            return;
        StartCoroutine(StatusFXAndFade(new StatusTextInfo { effectType = statusEffectInfo.EffectType}, statusEffectInfo.Target.transform.position));
    }

    IEnumerator StatusFXAndFade(StatusTextInfo statusTextInfo, Vector3 position)
    {
        GameObject _statusText = Instantiate(_damageNumberPrefab, position + Vector3.up * heightOffset * m_GameManager.ActorSize, Quaternion.identity, transform);
        _statusText.TryGetComponent(out TextMeshPro textMesh);
        if (textMesh == null)
        {
            Logging.Instance.Log("TextMeshPro component not found on the damage number prefab.");
            yield break;
        }

        string effectText = "";
        Color effectColor = Color.white;
        switch (statusTextInfo.effectType)
        {
            case StatusEffectType.Poison:
                effectText = "Poisoned";
                effectColor = _poisonDamageColor;
                break;
            case StatusEffectType.Freeze:
                effectText = "Frozen";
                effectColor = _freezeDamageColor;
                break;
            case StatusEffectType.Curse:
                effectText = "Cursed";
                effectColor = _curseDamageColor;
                break;
            case StatusEffectType.Bleed:
                effectText = "Bleeding";
                effectColor = _bleedDamageColor;
                break;
        }
        textMesh.SetText(effectText);
        textMesh.color = effectColor;
        float elapsedTime = 0f;
        while (elapsedTime < timeOnScreen)
        {
            elapsedTime += Time.deltaTime;
            _statusText.transform.position += new Vector3(0, 1) * numberSpeed * Time.deltaTime;
            yield return null;
        }
        while (textMesh.color.a > 0)
        {
            textMesh.color -= new Color(0, 0, 0, 1) * Time.deltaTime * 3f;
            yield return null;
        }
        Destroy(_statusText);
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe(GameEvent.EnemyDamaged, ShowDamageNumber);
        EventBus.Unsubscribe(GameEvent.HeroDamaged, ShowDamageNumber);
        EventBus.Unsubscribe(GameEvent.HeroHealed, ShowHealingNumber);
        EventBus.Unsubscribe(GameEvent.DamageEvent, ShowDamageNumber);
        EventBus.Unsubscribe(GameEvent.StatusEffectActivated, ShowStatusEffect);
    }
}

class NumberInfo
{
    public float Number;
    public bool Crit;
    public bool Miss;
    public DamageType numberType;
}

class StatusTextInfo
{
    public StatusEffectType effectType;
}