using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;

public class DialogueBox : MonoBehaviour
{
    #region Singleton
    public static DialogueBox Instance;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    #endregion

    [SerializeField] GameObject dialogueBox;
    [SerializeField] Image dialoguePortrait;
    [SerializeField] TextMeshProUGUI dialogueText;

    List<DialogueData> dialogueQueue = new List<DialogueData>();
    Coroutine currentDialogueCoroutine;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        Initialize();
    }

    private void Initialize()
    {
        EventBus.Subscribe(GameEvent.BossSpawned, ShowIntroDialogue);
        EventBus.Subscribe(GameEvent.BossDefeated, ShowOutroDialogue);

        dialogueBox.SetActive(false);
    }

    private void OnDestroy()
    {
        EventBus.Unsubscribe(GameEvent.BossSpawned, ShowIntroDialogue);
        EventBus.Unsubscribe(GameEvent.BossDefeated, ShowOutroDialogue);
    }

    void ShowIntroDialogue(object paramater)
    {
        LevelSO level = paramater as LevelSO;

        if (level.DialoguePortrait == null || string.IsNullOrEmpty(level.DialogueBeforeBoss))
            return;

        dialogueQueue.Add(new DialogueData(level.DialogueBeforeBoss, level.DialoguePortrait));        
        if (currentDialogueCoroutine == null)
        {
            currentDialogueCoroutine = StartCoroutine(DisplayDialogue());
        }
    }

    void ShowOutroDialogue(object paramater)
    {
        LevelSO level = paramater as LevelSO;

        if (level.DialoguePortrait == null || string.IsNullOrEmpty(level.DialogueAfterBoss))
            return;

        dialogueQueue.Add(new DialogueData(level.DialogueAfterBoss, level.DialoguePortrait));
        if (currentDialogueCoroutine == null)
        {
            currentDialogueCoroutine = StartCoroutine(DisplayDialogue());
        }
    }

    IEnumerator DisplayDialogue()
    {
        if (dialogueQueue.Count == 0)
        {
            currentDialogueCoroutine = null;
            yield break;
        }

        dialogueBox.SetActive(true);
        dialoguePortrait.sprite = dialogueQueue[0].portrait;
        dialogueText.text = dialogueQueue[0].text;

        // allow skip later
        yield return new WaitForSeconds(5f);

        dialogueQueue.RemoveAt(0);
        dialogueBox.SetActive(false);

        if (dialogueQueue.Count > 0)
            currentDialogueCoroutine = StartCoroutine(DisplayDialogue());
        else
            currentDialogueCoroutine = null;
    }
}

struct DialogueData
{
    public string text;
    public Sprite portrait;
    public DialogueData(string text, Sprite portrait)
    {
        this.text = text;
        this.portrait = portrait;
    }
}