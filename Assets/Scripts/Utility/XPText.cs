using UnityEngine;
using System.Collections.Generic;
using Sisus.Init;
using UnityEngine.UIElements;
using OverlayHeroes.Core;
using BigInteger = System.Numerics.BigInteger;

namespace OverlayHeroes.Runtime
{

public class XPText : MonoBehaviour<EconomyManager>
{
    EconomyManager m_EconomyManager;
    Label m_xpText;
    VisualElement essenceChanges;
    GameManager game;
    Button potionButton;
    VisualElement potionFill;
    VisualElement potionBoost;
    VisualElement potionSecondChevron;
    Label potionTooltip;
    VisualElement potionTargets;
    readonly Dictionary<Sprite, RenderTexture> monochromePortraits = new();
    Material monochromePortraitMaterial;
    float potionRecharge;
    System.IDisposable menuPlacementSubscription;
    System.IDisposable essenceChangeSubscription;

    protected override void Init(EconomyManager economyManager)
    {
        this.m_EconomyManager = economyManager;
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        m_EconomyManager.Essence.OnValueChanged += UpdateText;
        VisualElement hud = ToolkitView.Mount(this, "Hud", 101f);
        VisualElement controls = hud.Q("root");
        controls.EnableInClassList("hud-controls-top", GameSettings.CurrentMenuPlacement == MenuPlacement.Top);
        menuPlacementSubscription = RuntimeEvents.MenuPlacementChanged.Subscribe(
            placement => controls.EnableInClassList("hud-controls-top", placement == MenuPlacement.Top));
        m_xpText = hud.Q<Label>("essence");
        essenceChanges = hud.Q("essenceChanges");
        essenceChangeSubscription = m_EconomyManager.EssenceChanged.Subscribe(ShowEssenceChange);
        hud.Q<Label>("hideTooltip").text = $"Hide ({HideBehavior.Shortcut})";
        BindMenuButtons(hud);
        BindHealingPotion(hud);
        InventoryView inventory = null;
        var waveRewards = new WaveRewardView(hud, () => inventory.Open(game?.Campaign));
        inventory = new InventoryView(hud, () => game?.Heroes?.GetHeroParty());
        hud.Q<Button>("inventoryButton").clicked += () => inventory.Toggle(game?.Campaign);
        hud.schedule.Execute(() =>
        {
            if (game == null)
                Service.TryGetFor(this, out game);
            waveRewards.Refresh(game?.Campaign);
            inventory.Refresh(game?.Campaign);
        }).Every(33);
        UpdateText(m_EconomyManager.Essence.Value);
    }

    void BindMenuButtons(VisualElement hud)
    {
        var tarotMenu = FindFirstObjectByType<TarotMenu>();
        var settingsMenu = FindFirstObjectByType<SettingsMenu>();

        if (tarotMenu != null)
            hud.Q<Button>("tarotButton").clicked += tarotMenu.ToggleMenu;
        if (settingsMenu != null)
        {
            hud.Q<Button>("settingsButton").clicked += settingsMenu.ToggleMenu;
            hud.Q<Button>("quitButton").clicked += settingsMenu.ShowQuitConfirmation;
        }

        hud.Q<Button>("hideButton").clicked += () => RuntimeEvents.ToggleGameVisibility.Publish(Unit.Value);
    }

    void BindHealingPotion(VisualElement hud)
    {
        potionButton = hud.Q<Button>("healingPotionButton");
        potionFill = hud.Q("healingPotionFill");
        potionBoost = hud.Q("healingPotionBoost");
        potionSecondChevron = hud.Q("healingPotionSecondChevron");
        potionTooltip = hud.Q<Label>("healingPotionTooltip");
        potionTargets = hud.Q("healingPotionTargets");
        potionFill.generateVisualContent += DrawPotionFill;
        potionButton.clicked += () =>
        {
            bool open = potionTargets.ClassListContains("is-hidden");
            ToolkitView.SetVisible(potionTargets, open);
            RefreshHealingPotion();
        };
        potionButton.schedule.Execute(RefreshHealingPotion).Every(33);
        RefreshHealingPotion();
    }

    void RefreshHealingPotion()
    {
        if (game == null)
            Service.TryGetFor(this, out game);

        HeroManager heroManager = game == null ? null : game.Heroes;
        var party = heroManager == null ? null : heroManager.GetHeroParty();
        float remaining = heroManager == null ? 0f : heroManager.HealingPotionCooldownRemaining;
        bool coolingDown = remaining > 0f;
        bool available = !coolingDown && party?.Count > 0 && game.CurrentGameState != GameState.Reward;
        potionButton.SetEnabled(available);
        potionButton.EnableInClassList("healing-potion-cooling-down", coolingDown);
        ToolkitView.SetVisible(potionFill, coolingDown);
        potionTooltip.text = coolingDown ? $"Healing Potion ({Mathf.CeilToInt(remaining)}s)" : "Healing Potion";
        if (coolingDown)
        {
            potionRecharge = Mathf.Clamp01(1f - remaining / heroManager.HealingPotionCooldownDuration);
            potionFill.MarkDirtyRepaint();
        }
        if (!available)
            ToolkitView.SetVisible(potionTargets, false);
        bool pickerOpen = !potionTargets.ClassListContains("is-hidden");
        int boost = heroManager == null ? 0 : heroManager.HealingPotionCooldownBoost;
        bool showBoost = boost > 0 && !pickerOpen;
        ToolkitView.SetVisible(potionBoost, showBoost);
        ToolkitView.SetVisible(potionSecondChevron, boost > 1);
        potionButton.parent.EnableInClassList("has-cooldown-boost", showBoost);
        if (!pickerOpen)
            return;

        for (int i = 0; i < party.Count; i++)
        {
            Hero hero = party[i];
            if (i == potionTargets.childCount || !ReferenceEquals(potionTargets[i].userData, hero))
            {
                while (potionTargets.childCount > i)
                    potionTargets.RemoveAt(i);

                HeroData data = hero == null ? null : hero.GetHeroData();
                var target = new Button(() =>
                {
                    if (heroManager.TryUseHealingPotion(hero))
                        ToolkitView.SetVisible(potionTargets, false);
                    RefreshHealingPotion();
                }) { userData = hero, tooltip = data?.HeroName };
                target.AddToClassList("hud-button");
                target.AddToClassList("healing-potion-target");
                ToolkitView.SetSprite(target, data?.heroPortrait);
                if (data != null && data.heroPortrait == null)
                    target.text = data.HeroName;
                potionTargets.Add(target);
            }
            var portraitButton = (Button)potionTargets[i];
            bool eligible = heroManager.CanReceiveHealingPotion(hero);
            if (portraitButton.enabledSelf != eligible)
            {
                Sprite portrait = hero == null ? null : hero.GetHeroData()?.heroPortrait;
                if (!eligible && portrait != null)
                    portraitButton.style.backgroundImage = new StyleBackground(Background.FromRenderTexture(MonochromePortrait(portrait)));
                else
                    ToolkitView.SetSprite(portraitButton, portrait);
                portraitButton.SetEnabled(eligible);
            }

            ActorHealthState healthState = eligible ? hero.HealthState : ActorHealthState.None;
            portraitButton.style.unityBackgroundImageTintColor = healthState switch
            {
                ActorHealthState.Unhealthy => PortraitPulse(new Color(1f, 0.44f, 0.44f), 2f),
                ActorHealthState.Critical => PortraitPulse(new Color(1f, 0.28f, 0.28f), 0.65f),
                _ => new StyleColor(StyleKeyword.Null)
            };
        }
        while (potionTargets.childCount > party.Count)
            potionTargets.RemoveAt(potionTargets.childCount - 1);
    }

    static StyleColor PortraitPulse(Color peak, float period)
    {
        float pulse = 0.5f - 0.5f * Mathf.Cos(Time.unscaledTime * (2f * Mathf.PI / period));
        return new StyleColor(Color.Lerp(Color.white, peak, pulse));
    }

    RenderTexture MonochromePortrait(Sprite portrait)
    {
        if (monochromePortraits.TryGetValue(portrait, out RenderTexture thumbnail))
            return thumbnail;

        if (monochromePortraitMaterial == null)
            monochromePortraitMaterial = new Material(Resources.Load<Shader>("UI Toolkit/MonochromePortrait"));

        const float thumbnailSize = 96f;
        Vector2 size = portrait.rect.size;
        size *= thumbnailSize / Mathf.Max(size.x, size.y);
        thumbnail = new RenderTexture(Mathf.Max(1, Mathf.RoundToInt(size.x)), Mathf.Max(1, Mathf.RoundToInt(size.y)), 0,
            RenderTextureFormat.ARGB32);
        monochromePortraitMaterial.SetVector("_PortraitUV", UnityEngine.Sprites.DataUtility.GetOuterUV(portrait));
        RenderTexture previous = RenderTexture.active;
        Graphics.Blit(portrait.texture, thumbnail, monochromePortraitMaterial);
        RenderTexture.active = previous;
        monochromePortraits.Add(portrait, thumbnail);
        return thumbnail;
    }

    void DrawPotionFill(MeshGenerationContext context)
    {
        Sprite icon = potionButton.resolvedStyle.backgroundImage.sprite;
        Rect area = potionFill.contentRect;
        float halfSize = Mathf.Min(area.width, area.height) * 0.5f;
        if (icon == null || halfSize <= 0f || potionRecharge <= 0f)
            return;

        // Split the sweep at each corner and edge midpoint so it follows the square icon.
        const int fullSweepSegments = 8;
        float sweep = potionRecharge * fullSweepSegments;
        int segments = Mathf.CeilToInt(sweep);
        Vector4 uv = UnityEngine.Sprites.DataUtility.GetOuterUV(icon);
        MeshWriteData mesh = context.Allocate(segments + 2, segments * 3, icon.texture);
        mesh.SetNextVertex(CreateVertex(Vector2.zero));
        for (int i = 0; i <= segments; i++)
        {
            float angle = Mathf.Min(i, sweep) * (2f * Mathf.PI / fullSweepSegments);
            var direction = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle));
            direction /= Mathf.Max(Mathf.Abs(direction.x), Mathf.Abs(direction.y));
            mesh.SetNextVertex(CreateVertex(direction));
            if (i == 0)
                continue;
            mesh.SetNextIndex(0);
            mesh.SetNextIndex((ushort)i);
            mesh.SetNextIndex((ushort)(i + 1));
        }

        Vertex CreateVertex(Vector2 point) => new Vertex
        {
            position = (Vector3)(area.center + point * halfSize) + Vector3.forward * Vertex.nearZ,
            tint = Color.white,
            uv = new Vector2(Mathf.Lerp(uv.x, uv.z, (point.x + 1f) * 0.5f),
                Mathf.Lerp(uv.y, uv.w, (1f - point.y) * 0.5f))
        };
    }

    void ShowEssenceChange(BigInteger change)
    {
        var popup = new VisualElement { pickingMode = PickingMode.Ignore };
        popup.AddToClassList("essence-change");
        var label = new Label(change.Sign > 0 ? $"+{change}" : change.ToString())
        {
            pickingMode = PickingMode.Ignore,
            enableRichText = false
        };
        label.AddToClassList("essence-change-amount");
        label.EnableInClassList("essence-change-spent", change.Sign < 0);
        popup.Add(label);

        popup.RegisterCallback<GeometryChangedEvent>(StartEssenceChangeAnimation);
        essenceChanges.Insert(0, popup);
    }

    static void StartEssenceChangeAnimation(GeometryChangedEvent evt)
    {
        var popup = (VisualElement)evt.currentTarget;
        popup.UnregisterCallback<GeometryChangedEvent>(StartEssenceChangeAnimation);
        popup.schedule.Execute(() =>
        {
            popup.AddToClassList("essence-change-floating");
            popup.schedule.Execute(popup.RemoveFromHierarchy).StartingIn(2000);
        });
    }

    void UpdateText(BigInteger essence)
    {
        if (m_xpText != null)
        {
            m_xpText.text = essence.ToString();
        }
    }

    void OnDestroy()
    {
        foreach (RenderTexture portrait in monochromePortraits.Values)
            Destroy(portrait);
        if (monochromePortraitMaterial != null)
            Destroy(monochromePortraitMaterial);
        menuPlacementSubscription?.Dispose();
        essenceChangeSubscription?.Dispose();
        if (m_EconomyManager != null) m_EconomyManager.Essence.OnValueChanged -= UpdateText;
    }
}
}
