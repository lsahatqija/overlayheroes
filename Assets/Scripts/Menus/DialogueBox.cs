using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Sisus.Init;

public class DialogueBox : MonoBehaviour<HeroManager>
{
    #region Singleton
    public static DialogueBox Instance;

    protected override void OnAwake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(gameObject);
    }
    #endregion

    HeroManager m_heroManager;

    [SerializeField] GameObject dialogueBox;
    [SerializeField] Image rightDialoguePortrait;
    [SerializeField] Image leftDialoguePortrait;
    [SerializeField] TextMeshProUGUI talkerName;
    [SerializeField] TextMeshProUGUI dialogueText;

    List<DialogueData> dialogueQueue = new List<DialogueData>();
    Coroutine currentDialogueCoroutine;
    protected override void Init(HeroManager heroManager)
    {
        this.m_heroManager = heroManager;
    }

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

        if (level.BossIntro == null)
            return;

        dialogueQueue.Add(new DialogueData(level.BossIntro.TalkerName, level.BossIntro.DialogueText, level.BossIntro.DialoguePortrait, true));        
        if (currentDialogueCoroutine == null)
        {
            currentDialogueCoroutine = StartCoroutine(DisplayDialogue());
        }

        ShowHeroReply(level.HeroIntroReply);
    }

    void ShowHeroReply(object parameter)
    {
        List<Dialogue> replies = parameter as List<Dialogue>;

        if (replies == null || replies.Count == 0) return;

        // only pick from replies from heroes in the party
        List<Dialogue> validReplies = new List<Dialogue>();
        foreach (Dialogue reply in replies)
        {
            System.Enum.TryParse(reply.TalkerName, out HeroClass heroClass);
            if (m_heroManager.IsHeroInParty(heroClass))
            {
                reply.TalkerName = m_heroManager.GetHeroByClass(heroClass).GetHeroData().HeroName;
                validReplies.Add(reply);
            }
        }

        if (validReplies.Count == 0) return;
        Dialogue selectedReply = validReplies[Random.Range(0, validReplies.Count)];
        dialogueQueue.Add(new DialogueData(selectedReply.TalkerName, selectedReply.DialogueText, selectedReply.DialoguePortrait, false));
        if (currentDialogueCoroutine == null)
        {
            currentDialogueCoroutine = StartCoroutine(DisplayDialogue());
        }
    }

    void ShowOutroDialogue(object paramater)
    {
        LevelSO level = paramater as LevelSO;

        if (level.BossOutro == null) return;

        dialogueQueue.Add(new DialogueData(level.BossIntro.TalkerName, level.BossOutro.DialogueText, level.BossOutro.DialoguePortrait, true));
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
        if (dialogueQueue[0].isRight)
        {
            rightDialoguePortrait.transform.parent.gameObject.SetActive(true);
            leftDialoguePortrait.transform.parent.gameObject.SetActive(false);
        }
        else
        {
            rightDialoguePortrait.transform.parent.gameObject.SetActive(false);
            leftDialoguePortrait.transform.parent.gameObject.SetActive(true);
        }
        rightDialoguePortrait.sprite = leftDialoguePortrait.sprite = dialogueQueue[0].portrait;
        dialogueText.SetText(dialogueQueue[0].text);
        talkerName.SetText(dialogueQueue[0].talkerName);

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
    public string talkerName;
    public string text;
    public Sprite portrait;
    public bool isRight;
    public DialogueData(string talker, string text, Sprite portrait, bool isRight)
    {
        this.talkerName = talker;
        this.text = text;
        this.portrait = portrait;
        this.isRight = isRight;
    }
}