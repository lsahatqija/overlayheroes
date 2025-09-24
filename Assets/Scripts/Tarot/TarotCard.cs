using UnityEngine;

[CreateAssetMenu(fileName = "New Tarot Card", menuName = "Tarot/Tarot Card")]
public class TarotCard : ScriptableObject
{
    public string cardName;
    public string cardSubtitle;
    [TextArea] public string cardDescription;
    [TextArea] public string cardFlavorText;
    public Sprite cardSprite;

    public virtual void ApplyEffect(GameObject target)
    {
        Debug.Log($"Applying effect of {cardName} to {target.name}");
        // Implement specific effect logic in derived classes
    }

    public virtual void RemoveEffect(GameObject target)
    {
        Debug.Log($"Removing effect of {cardName} from {target.name}");
        // Implement specific removal logic in derived classes
    }
}
