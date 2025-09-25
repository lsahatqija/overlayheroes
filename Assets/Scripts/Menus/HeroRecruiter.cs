using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class HeroRecruiter : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [SerializeField] private GameObject heroPrefab;
    Hero hero;

    [SerializeField] private TextMeshProUGUI m_HeroName;
    [SerializeField] Image heroPortrait;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        heroPrefab.TryGetComponent(out hero);
        Initialize();
    }

    public void AssignHeroPrefab(GameObject prefab)
    {
        heroPrefab = prefab;
        heroPrefab.TryGetComponent(out hero);
        Initialize();
    }

    void Initialize()
    {
        if (hero == null)
            return;

        m_HeroName.SetText(hero.GetHeroData().HeroClass.ToString());
        heroPortrait.sprite = hero.GetHeroData().heroPortrait;
    }

    public void AttemptRecruit()
    {          
        if (heroPrefab == null)
            return;
        Logging.Instance.Log($"Attempting to recruit {hero.GetHeroData().HeroClass}");
        HeroRecruiterMenu.Instance.RecruitHero(heroPrefab);
    }
    public void OnPointerEnter(PointerEventData eventData)
    {
        //heroPortrait.transform.parent.localScale = Vector3.one * defaultScale * increasedScaleRate;
        m_HeroName.color = Color.yellow;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
//heroPortrait.transform.parent.localScale = Vector3.one * defaultScale;
        m_HeroName.color = Color.white;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (hero == null)
            return;

        Logging.Instance.Log($"Clicked on {hero.GetHeroData().HeroClass}");
        if (eventData.button == PointerEventData.InputButton.Right)
        {
            EventBus.Publish(GameEvent.HeroInspect, hero);
        }
    }
}
