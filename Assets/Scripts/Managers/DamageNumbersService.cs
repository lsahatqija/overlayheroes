using IDisposable = System.IDisposable;
using System.Collections;
using TMPro;
using UnityEngine;
using Sisus.Init;
using OverlayHeroes.Combat;

namespace OverlayHeroes.Runtime
{

[Service]
public class DamageNumbersService : MonoBehaviour<GameManager, GameSettings>
{
    GameManager m_GameManager;
    GameSettings m_GameSettings;

    GameObject _damageNumberPrefab;

    VisualFXSettingsSO visualFXSettings;
    IDisposable damageSubscription;
    IDisposable healingSubscription;
    IDisposable statusSubscription;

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
        damageSubscription = CombatEvents.DamageResolved.Subscribe(ShowDamageNumber);
        healingSubscription = CombatEvents.HealingResolved.Subscribe(ShowHealingNumber);
        statusSubscription = CombatEvents.StatusActivated.Subscribe(ShowStatusEffect);

        _damageNumberPrefab = RuntimeAssets.Catalog?.damageNumberPrefab;
        visualFXSettings = RuntimeAssets.Catalog?.visualFxSettings;
        if (visualFXSettings == null)
        {
            Logging.Instance.Log("VisualFXSettingsSO not found in Resources/Settings/VisualFXSettings");
            Debug.LogWarning("VisualFXSettingsSO not found in Resources/Settings/VisualFXSettings. Creating a new instance with default values.");
            visualFXSettings = ScriptableObject.CreateInstance<VisualFXSettingsSO>();
        }
    }

    void ShowDamageNumber(DamageObject damageObject)
    {
        if (damageObject == null || !CanShowNumbers)
            return;

        GameObject _damageNumber = Instantiate(_damageNumberPrefab, damageObject.Target.transform.position + Vector3.up * visualFXSettings.HeightOffset * m_GameSettings.gameSettings.CharacterSize, Quaternion.identity, transform);
        StartCoroutine(NumberFXAndFade(_damageNumber, new NumberInfo { Number = damageObject.DamageAmount, Crit = damageObject.Crit, Outcome = damageObject.Outcome, numberType = damageObject.DamageType }));
    }

    void ShowHealingNumber(HealInfo healInfo)
    {
        if (healInfo == null || !CanShowNumbers)
            return;
        GameObject _damageNumber = Instantiate(_damageNumberPrefab, healInfo.Target.transform.position + Vector3.up * visualFXSettings.HeightOffset * m_GameSettings.gameSettings.CharacterSize, Quaternion.identity, transform);
        StartCoroutine(NumberFXAndFade(_damageNumber, new NumberInfo { Number = healInfo.HealAmount, numberType = DamageType.Holy }));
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

        if (numberInfo.Outcome != DamageOutcome.Hit)
        {
            textMesh.SetText(numberInfo.Outcome == DamageOutcome.Dodge ? "DODGE" : "MISS");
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

    void ShowStatusEffect(StatusEffectInfo statusEffectInfo)
    {
        if (statusEffectInfo == null || !CanShowNumbers)
            return;
        StartCoroutine(StatusFXAndFade(new StatusTextInfo { effectType = statusEffectInfo.EffectType}, statusEffectInfo.Target.transform.position));
    }

    private bool CanShowNumbers => _damageNumberPrefab != null && visualFXSettings != null &&
        m_GameSettings != null && m_GameSettings.gameSettings != null;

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
        damageSubscription?.Dispose();
        healingSubscription?.Dispose();
        statusSubscription?.Dispose();
    }
}

class NumberInfo
{
    public float Number;
    public bool Crit;
    public DamageOutcome Outcome;
    public DamageType numberType;
}

class StatusTextInfo
{
    public StatusEffectType effectType;
}
}
