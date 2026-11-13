using System.Collections;
using TMPro;
using UnityEngine;
using Sisus.Init;

namespace OverlayHeroes.Runtime
{

[Service]
public class DamageNumbersService : MonoBehaviour<GameManager, GameSettings>
{
    GameManager m_GameManager;
    GameSettings m_GameSettings;

    GameObject _damageNumberPrefab;

    VisualFXSettingsSO visualFXSettings;

    protected override void Init(GameManager gameManager, GameSettings gameSettings)
    {
        m_GameManager = gameManager;
        m_GameSettings = gameSettings;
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

        _damageNumberPrefab = Resources.Load<GameObject>("Prefabs/DamageNumber");
        visualFXSettings = Resources.Load<VisualFXSettingsSO>("Settings/VisualFXSettings");
        if (visualFXSettings == null)
        {
            Logging.Instance.Log("VisualFXSettingsSO not found in Resources/Settings/VisualFXSettings");
            Debug.LogWarning("VisualFXSettingsSO not found in Resources/Settings/VisualFXSettings. Creating a new instance with default values.");
            visualFXSettings = ScriptableObject.CreateInstance<VisualFXSettingsSO>();
        }
    }

    void ShowDamageNumber(object parameter)
    {
        //DamageInfo damageInfo = parameter as DamageInfo;
        DamageObject damageObject = parameter as DamageObject;
        if (damageObject == null)
            return;

        GameObject _damageNumber = Instantiate(_damageNumberPrefab, damageObject.Target.transform.position + Vector3.up * visualFXSettings.HeightOffset * m_GameSettings.gameSettings.CharacterSize, Quaternion.identity, transform);
        StartCoroutine(NumberFXAndFade(_damageNumber, new NumberInfo { Number = damageObject.DamageAmount, Crit = damageObject.Crit, Miss = damageObject.Miss, numberType = damageObject.DamageType }));
    }

    void ShowHealingNumber(object parameter)
    {
        HealInfo healInfo = parameter as HealInfo;
        if (healInfo == null)
            return;
        GameObject _damageNumber = Instantiate(_damageNumberPrefab, healInfo.Target.transform.position + Vector3.up * visualFXSettings.HeightOffset * m_GameSettings.gameSettings.CharacterSize, Quaternion.identity, transform);
        StartCoroutine(NumberFXAndFade(_damageNumber, new NumberInfo { Number = healInfo.HealAmount, Crit = false, Miss = false, numberType = DamageType.Holy }));
    }

    IEnumerator NumberFXAndFade(GameObject _damageNumber, NumberInfo numberInfo)
    {
        // small horizontal position variation
        _damageNumber.transform.position += new Vector3(Random.Range(-.25f, .25f), 0, 0);

        _damageNumber.TryGetComponent(out TextMeshPro textMesh);
        if (textMesh == null)
        {
            Logging.Instance.Log("TextMeshPro component not found on the damage number prefab.", LoggingLevel.Warning);
            yield break;
        }

        string displayText = ProcessNumber(numberInfo.Number);
        textMesh.SetText(displayText);
        Color numberColor = Color.white;
        switch (numberInfo.numberType)
        {
            case DamageType.Physical:
                numberColor = visualFXSettings.PhysicalDamageColor;
                break;
            case DamageType.Arcane:
                numberColor = visualFXSettings.MagicDamageColor;
                break;
            case DamageType.Poison:
                numberColor = visualFXSettings.PoisonDamageColor;
                break;
            case DamageType.Freeze:
                numberColor = visualFXSettings.FreezeDamageColor;
                break;
            case DamageType.Curse:
                numberColor = visualFXSettings.CurseDamageColor;
                break;
            case DamageType.Bleed:
                numberColor = visualFXSettings.BleedDamageColor;
                break;
            default:
                numberColor = visualFXSettings.HealColor;
                break;
        }

        if (numberInfo.Miss)
        {
            textMesh.SetText("Dodge");
            numberColor = visualFXSettings.MissColor;
        }
        else if (numberInfo.Crit)
        {
            textMesh.SetText("<b>~"+displayText+"~</b>");
        }

        textMesh.color = numberColor;

        float elapsedTime = 0f;
        while (elapsedTime < visualFXSettings.TimeOnScreen)
        {
            elapsedTime += Time.deltaTime;
            _damageNumber.transform.position += new Vector3(0, 1) * visualFXSettings.NumberSpeed * Time.deltaTime;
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
        GameObject _statusText = Instantiate(_damageNumberPrefab, position + Vector3.up * visualFXSettings.HeightOffset * m_GameSettings.gameSettings.CharacterSize, Quaternion.identity, transform);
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
                effectColor = visualFXSettings.PoisonDamageColor;
                break;
            case StatusEffectType.Freeze:
                effectText = "Frozen";
                effectColor = visualFXSettings.FreezeDamageColor;
                break;
            case StatusEffectType.Curse:
                effectText = "Cursed";
                effectColor = visualFXSettings.CurseDamageColor;
                break;
            case StatusEffectType.Bleed:
                effectText = "Bleeding";
                effectColor = visualFXSettings.BleedDamageColor;
                break;
        }
        textMesh.SetText(effectText);
        textMesh.color = effectColor;
        float elapsedTime = 0f;
        while (elapsedTime < visualFXSettings.TimeOnScreen)
        {
            elapsedTime += Time.deltaTime;
            _statusText.transform.position += new Vector3(0, 1) * visualFXSettings.NumberSpeed * Time.deltaTime;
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
}
