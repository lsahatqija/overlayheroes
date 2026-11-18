using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace OverlayHeroes.Runtime
{

public class EnemyCard : MonoBehaviour
{
    [SerializeField] TextMeshProUGUI enemyName;
    [SerializeField] Image enemyPortrait;

    public void SetCardValue(string enemy, Sprite portrait)
    {
        enemyName.SetText(enemy);
        enemyPortrait.sprite = portrait;
    }
}
}
