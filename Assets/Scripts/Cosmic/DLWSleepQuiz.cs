using System;
using System.Collections;
using MahjongGame.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    internal sealed class DLWSleepQuiz : MonoBehaviour
    {
        [Serializable] private sealed class Question { public string id,text;public string[] options; }
        [Serializable] private sealed class RequestBody { public string action,characterId,activityId,transactionId,questionId,utcDay,language; public int answerIndex; }
        [Serializable] private sealed class Response
        {
            public bool success,exhausted,correct,duplicate;
            public string error,utcDay,explanation;
            public int answeredCount,rewardSolars,correctAnswerIndex;
            public Question question;
            public DLWOnlineImperialWalletSnapshot wallet;
        }
        private string character,session,transaction,day;
        private TMP_Text heading,question,notice;
        private Button[] choices;
        private Button retry;
        private Image rewardBadge;
        private DLWSleepUiReveal reveal;
        private Question current;
        private DLWSleepLoreFacts facts;
        private DLWSleepSkipActions skip;
        private bool busy,finished;
        private bool StillHere=>this!=null && gameObject.activeInHierarchy && character==DLWOnlineCharacterRosterService.ActiveCharacterId && session==ProfileService.GetCurrentSessionToken();
        internal static DLWSleepQuiz Build(RectTransform parent,string character,string session,string transaction,DLWSleepSkipActions skip)
        {
            var root=new GameObject("Sector34SleepQuiz",typeof(RectTransform),typeof(Image));root.transform.SetParent(parent,false);
            DLWSleepUiStyle.Panel(root.GetComponent<Image>());
            root.AddComponent<DLWSlumsCopperWindowStyle>();
            var reveal=DLWSleepUiReveal.Attach(root,true);
            DLWMarketUi.SetAnchors((RectTransform)root.transform,new Vector2(.14f,.28f),new Vector2(.86f,.82f));
            var quiz=root.AddComponent<DLWSleepQuiz>();quiz.reveal=reveal;quiz.character=character;quiz.session=session;quiz.transaction=transaction;quiz.skip=skip;
            quiz.heading=DLWObjectWindowUi.Label(root.transform,"QuizTitle",GameLocalization.Text("dlw.home.sleep.quiz_title"),32f,new Vector2(.06f,.85f),new Vector2(.94f,.98f));
            quiz.heading.alignment=TextAlignmentOptions.Center;quiz.heading.color=new Color(.91f,.74f,.40f);quiz.heading.raycastTarget=false;
            quiz.question=DLWObjectWindowUi.Label(root.transform,"Question","",42f,new Vector2(.07f,.61f),new Vector2(.93f,.84f));
            quiz.question.fontSizeMin=30f;quiz.question.richText=true;quiz.question.alignment=TextAlignmentOptions.Center;quiz.question.textWrappingMode=TextWrappingModes.Normal;quiz.question.raycastTarget=false;
            quiz.choices=new Button[4];
            for(int i=0;i<4;i++)
            {
                int answer=i;float left=.055f+(i%2)*.47f;float top=i < 2 ? .56f : .35f;
                var button=DLWObjectWindowUi.Button(root.transform,"Answer"+i,"",()=>quiz.Answer(answer),new Vector2(left,top-.17f),new Vector2(left+.42f,top));
                DLWSleepUiStyle.Button(button);button.interactable=false;
                var label=button.GetComponentInChildren<TMP_Text>();label.fontSizeMax=34f;label.fontSizeMin=25f;label.textWrappingMode=TextWrappingModes.Normal;
                quiz.choices[i]=button;
            }
            quiz.rewardBadge=new GameObject("RewardBadge",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            quiz.rewardBadge.transform.SetParent(root.transform,false);
            DLWMarketUi.SetAnchors(quiz.rewardBadge.rectTransform,new Vector2(.34f,.025f),new Vector2(.66f,.145f));
            DLWPhoneHudStyle.Round(quiz.rewardBadge,18f,new Color(.27f,.46f,.31f,.7f));
            quiz.rewardBadge.color=new Color(.035f,.075f,.045f,.8f);quiz.rewardBadge.raycastTarget=false;
            quiz.rewardBadge.gameObject.SetActive(false);
            quiz.notice=DLWObjectWindowUi.Label(root.transform,"QuizResult","",28f,new Vector2(.07f,.01f),new Vector2(.93f,.16f));
            quiz.notice.alignment=TextAlignmentOptions.Center;quiz.notice.raycastTarget=false;
            quiz.retry=DLWObjectWindowUi.Button(root.transform,"RetryQuiz",GameLocalization.Text("dlw.slums.quest.retry"),
                ()=>{if(!quiz.busy)quiz.StartCoroutine(quiz.Next());},new Vector2(.35f,.18f),new Vector2(.65f,.32f));
            DLWSleepUiStyle.Button(quiz.retry);quiz.retry.gameObject.SetActive(false);
            quiz.StartCoroutine(quiz.Begin());return quiz;
        }
        private IEnumerator Begin(){yield return new WaitForSecondsRealtime(1.8f);if(StillHere)yield return Next();}
        private void Update()
        {
            if(choices==null)return;
            bool enabled=current!=null && !busy && !finished && (skip==null || !skip.Busy);
            foreach(var button in choices)button.interactable=enabled;
        }
        private IEnumerator Next()
        {
            busy=true;rewardBadge.gameObject.SetActive(false);retry.gameObject.SetActive(false);notice.text=GameLocalization.Text("dlw.home.activity.loading");
            Response response=null;
            yield return Send("home_sleep_quiz_question",null,-1,value=>response=value);
            if(!StillHere)yield break;
            busy=false;
            if(response?.success!=true){notice.text=GameLocalization.Text("dlw.home.sleep.quiz_retry");current=null;foreach(var button in choices)button.gameObject.SetActive(false);retry.gameObject.SetActive(true);reveal.Ready();yield break;}
            if(response.exhausted)
            {
                finished=true;GetComponent<Image>().enabled=false;
                foreach(string decoration in new[]{"TopGlint","HeaderDivider"})transform.Find(decoration)?.gameObject.SetActive(false);
                heading.gameObject.SetActive(false);question.gameObject.SetActive(false);notice.gameObject.SetActive(false);
                foreach(var button in choices)button.gameObject.SetActive(false);
                facts=DLWSleepLoreFacts.Build((RectTransform)transform.parent);yield break;
            }
            current=response.question;day=response.utcDay;
            if(current?.options==null || current.options.Length!=4){current=null;notice.text=GameLocalization.Text("dlw.home.sleep.quiz_retry");yield break;}
            heading.text=GameLocalization.Format("dlw.home.sleep.quiz_progress",response.answeredCount,30);
            question.text=DLWSleepUiStyle.Highlight(current.text);notice.text=DLWSleepUiStyle.Highlight(GameLocalization.Text("dlw.home.sleep.quiz_reward"));
            for(int i=0;i<4;i++){choices[i].gameObject.SetActive(true);DLWSleepUiStyle.Button(choices[i]);choices[i].GetComponentInChildren<TMP_Text>().text=DLWSleepUiStyle.Highlight(current.options[i],false);}
            rewardBadge.gameObject.SetActive(true);
            reveal.Ready();
        }
        private void Answer(int index)
        {
            if(busy || current==null || finished || !StillHere || (skip!=null && skip.Busy))return;
            busy=true;rewardBadge.gameObject.SetActive(false);StartCoroutine(Submit(index));
        }
        private IEnumerator Submit(int index)
        {
            Response response=null;
            yield return Send("home_sleep_quiz_answer",current.id,index,value=>response=value);
            if(!StillHere)yield break;
            if(response?.success!=true)
            {
                busy=false;notice.text=GameLocalization.Text("dlw.home.sleep.quiz_retry");
                if(response?.error=="home-sleep-quiz-day-changed")yield return Next();
                yield break;
            }
            if(response.wallet!=null)DLWImperialCurrencyService.ApplyServer(response.wallet);
            if (!response.correct) choices[index].image.color=new Color(.32f,.10f,.065f);
            if (response.correctAnswerIndex>=0 && response.correctAnswerIndex<choices.Length)
                choices[response.correctAnswerIndex].image.color=new Color(.12f,.32f,.18f);
            notice.text=GameLocalization.Text(response.correct?"dlw.home.sleep.quiz_correct":"dlw.home.sleep.quiz_wrong");
            if(!string.IsNullOrEmpty(response.explanation))notice.text+="\n"+response.explanation;
            notice.text=DLWSleepUiStyle.Highlight(notice.text);
            yield return new WaitForSecondsRealtime(3.5f);
            if(StillHere)yield return Next();
        }
        private IEnumerator Send(string action,string questionId,int answer,Action<Response> done)
        {
            string language=AppSettings.I==null?"tr":AppSettings.I.Language==GameLanguage.Russian?"ru":AppSettings.I.Language==GameLanguage.German?"de":AppSettings.I.Language==GameLanguage.Turkish?"tr":"en";
            using var request=new UnityWebRequest(BackendEndpoints.BuildUrl(BackendEndpoints.PrimaryBaseUrl,"/dynasty/world/characters/new-home"),"POST");
            request.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(new RequestBody
                {action=action,characterId=character,activityId="sleep",transactionId=transaction,questionId=questionId,answerIndex=answer,utcDay=day,language=language})));
            request.downloadHandler=new DownloadHandlerBuffer();request.timeout=15;
            request.SetRequestHeader("Content-Type","application/json");BackendEndpoints.ApplyClientVersionHeaders(request);ProfileService.ApplySessionAuthorization(request,session);
            yield return request.SendWebRequest();
            Response response=null;try{response=JsonUtility.FromJson<Response>(request.downloadHandler.text);}catch(ArgumentException){}
            done(StillHere?response:null);
        }
        internal void StopInteraction(){finished=true;StopAllCoroutines();foreach(var button in choices)button.interactable=false;}
        internal void Hide(){if(facts!=null)facts.Hide();gameObject.SetActive(false);}
    }
}
