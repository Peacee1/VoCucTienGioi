using System;

using System.Collections;

using System.Collections.Generic;

using System.IO;

using System.Linq;

using UnityEngine;

using UnityEngine.UI;

using UnityEngine.EventSystems;

using UnityEngine.InputSystem;

using UnityEngine.InputSystem.UI;

using UnityEngine.Networking;

using UnityEngine.SceneManagement;



public sealed class CultivationQuiz : MonoBehaviour

{

    public static string EntrySect;

    private bool leaving;

    [Serializable] public class Question

    {

        [TextArea] public string text;

        public string[] answers;

        [Range(0,3)] public int correct;

    }

    [Serializable] private class QuestionSet { public Question[] questions; }

    [Serializable] private class Config { public string url; public string token; }

    [Serializable] private class Roster { public List<DiscipleState> disciples; }

    [SerializeField] private string sect = "linhkhe";

    [SerializeField] private Question[] questions = {

        new Question {text="Cảnh giới nào đứng sau Nguyên Anh?",answers=new[]{"Trúc Cơ","Thiên Nhân","Luyện Khí","Kết Đan"},correct=1},

        new Question {text="Một ngày có bao nhiêu giờ?",answers=new[]{"12 giờ","18 giờ","24 giờ","36 giờ"},correct=2},

        new Question {text="Linh thú nào gắn với hình tượng rồng?",answers=new[]{"Bạch Hổ","Huyền Vũ","Chu Tước","Thanh Long"},correct=3}

    };

    private sealed class Guest

    {

        public RectTransform root;

        public RectTransform bubble;

        public Text chat;

        public float until;

    }

    private readonly Dictionary<string,DiscipleState> roster = new Dictionary<string,DiscipleState>(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string,Guest> guests = new Dictionary<string,Guest>(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string,string> pending = new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);

    private readonly Button[] choices = new Button[4];

    [SerializeField, TextArea(3,10)] private string prizeDescription =

        "Hạng 1\n1 Đá Cường Hóa Trang Bị · 4 Gói Trang Bị Bậc 3 · 4 Thập Thời Linh Đan\n\n"+

        "Hạng 2\n1 Đá Cường Hóa Trang Bị · 3 Gói Trang Bị Bậc 3 · 3 Thập Thời Linh Đan\n\n"+

        "Hạng 3\n1 Đá Cường Hóa Trang Bị · 2 Gói Trang Bị Bậc 3 · 2 Thập Thời Linh Đan\n\n"+

        "Hạng 4–10\n1 Đá Cường Hóa Trang Bị · 1 Gói Trang Bị Bậc 3 · 1 Thập Thời Linh Đan\n\n"+

        "Thưởng tham gia\n1 Thập Thời Linh Đan";

    private RectTransform stage, rulesPanel, rankingBoard;

    private Texture2D sparkTexture;

    private float rulesUntil, rankingUntil;

    private Text questionText, result, timer, ranking;

    private DateTimeOffset startsAt;

    private float questionEnds, revealEnds, questionOpened;

    private bool started, finished, revealing, replayingPending;

    private readonly Dictionary<string,int> submitted = new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string,int> scores = new Dictionary<string,int>(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string,double> answerTimes = new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);

    private readonly Dictionary<string,double> correctTimes = new Dictionary<string,double>(StringComparer.OrdinalIgnoreCase);

    [SerializeField] private AudioClip quizMusic;

    private AudioSource musicSource, soundSource;

    private AudioClip questionSound, tickSound, revealSound;

    private int lastTick=-1;

    private Font font;

    private int current;


    private CultivationChat chat;



    private void Start()

    {

        Application.runInBackground = true;

        musicSource=gameObject.AddComponent<AudioSource>();

        musicSource.playOnAwake=false;musicSource.loop=true;musicSource.spatialBlend=0;musicSource.volume=.16f;

        musicSource.clip=quizMusic;

        if(quizMusic!=null)musicSource.Play();

        soundSource=gameObject.AddComponent<AudioSource>();

        soundSource.playOnAwake=false;soundSource.spatialBlend=0;soundSource.volume=.35f;

        questionSound=GameResources.Load<AudioClip>("Shared/Cultivation/Audio/ArenaReady");

        tickSound=GameResources.Load<AudioClip>("Shared/Cultivation/Audio/ArenaTick");

        revealSound=GameResources.Load<AudioClip>("Shared/Cultivation/Audio/ArenaStart");

        if(!string.IsNullOrEmpty(EntrySect))sect=EntrySect;

        var questionAsset=Resources.Load<TextAsset>("LiveStream/Cultivation/Quiz/Questions25To34");

        if(questionAsset!=null)

        {

            var set=JsonUtility.FromJson<QuestionSet>(questionAsset.text);

            if(set?.questions!=null && set.questions.Length>0) questions=set.questions;

        }

        font=GameResources.Load<Font>("Shared/Cultivation/Fonts/BarlowSemiCondensed-SemiBold") ??

            GameResources.Load<Font>("Shared/Cultivation/Fonts/BeVietnamPro-SemiBold");

        startsAt=new DateTimeOffset(2026,11,15,21,0,0,TimeSpan.FromHours(7));

        for(int i=questions.Length-1;i>0;i--)

        {

            int other=UnityEngine.Random.Range(0,i+1);

            (questions[i],questions[other])=(questions[other],questions[i]);

        }

        var cameraObject=new GameObject("Quiz Camera");

        var camera=cameraObject.AddComponent<Camera>();

        camera.clearFlags=CameraClearFlags.SolidColor;

        camera.backgroundColor=Color.black;

        camera.orthographic=true;

        camera.transform.position=new Vector3(0,0,-10);

        var canvasObject=new GameObject("Đố vui Canvas",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));

        var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;

        var scaler=canvasObject.GetComponent<CanvasScaler>();

        scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;

        scaler.referenceResolution=new Vector2(1080,1920);

        scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;

        if(EventSystem.current==null)new GameObject("Quiz Input",typeof(EventSystem),typeof(InputSystemUIInputModule));

        RectTransform root=canvasObject.GetComponent<RectTransform>();

        var background=Box(root,"Nền",Vector2.zero,new Vector2(1080,1920)).gameObject.AddComponent<RawImage>();

        background.texture=Resources.Load<Texture2D>("LiveStream/Cultivation/Quiz/Background");

        background.raycastTarget=false;

        Label(root,"ĐỐ VUI TÔNG MÔN",new Vector2(0,680),new Vector2(960,100),54);

        timer=Label(root,"",new Vector2(0,610),new Vector2(950,70),38);

        questionText=Label(root,"",new Vector2(0,470),new Vector2(920,260),42);

        for(int i=0;i<4;i++)

        {

            int answer=i;

            choices[i]=MakeButton(root,"",new Vector2(0,240-i*150),new Vector2(900,125),()=>{});

        }

        result=Label(root,"",new Vector2(-230,-345),new Vector2(560,140),30);

        var board=Box(root,"Bảng xếp hạng",new Vector2(310,-480),new Vector2(360,400));

        rankingBoard=board;

        var boardArt=board.gameObject.AddComponent<RawImage>();

        boardArt.texture=Resources.Load<Texture2D>("LiveStream/Cultivation/Quiz/LeaderboardFrame");

        boardArt.raycastTarget=false;

        Label(board,"XẾP HẠNG",new Vector2(0,165),new Vector2(290,45),28);

        ranking=Label(board,"Chưa có điểm",new Vector2(0,-5),new Vector2(270,290),21);

        ranking.alignment=TextAnchor.UpperLeft;

        rankingBoard.gameObject.SetActive(false);

        stage=Box(root,"Sàn tham gia",new Vector2(0,-655),new Vector2(980,320));

        rankingBoard.SetAsLastSibling();

        Label(root,"Bình luận để vào sàn",new Vector2(0,-850),new Vector2(900,60),26);

        rulesPanel=Box(root,"Thể lệ và phần thưởng",Vector2.zero,new Vector2(980,1450));

        var rulesBackground=rulesPanel.gameObject.AddComponent<RawImage>();

        rulesBackground.texture=Resources.Load<Texture2D>("LiveStream/Cultivation/Quiz/LeaderboardFrame");

        rulesBackground.raycastTarget=false;

        Label(rulesPanel,"THỂ LỆ VÀ PHẦN THƯỞNG",new Vector2(0,560),new Vector2(820,90),42);

        var viewport=Box(rulesPanel,"Nội dung cuộn",new Vector2(0,-20),new Vector2(810,1040));

        viewport.gameObject.AddComponent<RectMask2D>();

        var scrollTarget=viewport.gameObject.AddComponent<Image>();

        scrollTarget.color=Color.clear;

        scrollTarget.raycastTarget=true;

        var content=Box(viewport,"Nội dung",Vector2.zero,new Vector2(790,1650));

        content.anchorMin=content.anchorMax=new Vector2(.5f,1);

        content.pivot=new Vector2(.5f,1);

        var rulesText=Label(content,

            "THỂ LỆ\n\n30 câu hỏi A–B–C–D. Mỗi câu có 1 phút trả lời.\nBình luận A, B, C hoặc D. Chỉ tính đáp án hợp lệ đầu tiên mỗi câu.\nĐúng được 1 điểm. Bằng điểm, tổng thời gian trả lời đúng ít hơn xếp trên. Nghỉ 20 giây giữa hai câu.\nNgười có nhân vật trong tông môn được tham gia.\n\nPHẦN THƯỞNG\n\n"+prizeDescription,

            Vector2.zero,new Vector2(770,1650),28);

        rulesText.rectTransform.anchorMin=rulesText.rectTransform.anchorMax=new Vector2(.5f,1);

        rulesText.rectTransform.pivot=new Vector2(.5f,1);

        rulesText.alignment=TextAnchor.UpperLeft;

        Canvas.ForceUpdateCanvases();

        float rulesHeight=Mathf.Max(1040,rulesText.preferredHeight+30);

        content.sizeDelta=new Vector2(790,rulesHeight);

        rulesText.rectTransform.sizeDelta=new Vector2(770,rulesHeight);

        var scroll=viewport.gameObject.AddComponent<ScrollRect>();

        scroll.viewport=viewport;scroll.content=content;scroll.horizontal=false;

        scroll.movementType=ScrollRect.MovementType.Clamped;

        scroll.scrollSensitivity=50;

        var close=MakeButton(rulesPanel,"Đóng",new Vector2(0,-600),new Vector2(300,85),()=>rulesPanel.gameObject.SetActive(false));

        rulesPanel.gameObject.SetActive(false);

        chat=gameObject.AddComponent<CultivationChat>();chat.CommentReceived+=OnComment;

        StartCoroutine(LoadRoster());

        foreach(var button in choices){button.interactable=false;button.gameObject.SetActive(false);}

        questionText.text="Đố vui bắt đầu lúc 21:00";

        result.text="Bình luận A, B, C hoặc D · Chỉ tính đáp án đầu tiên";

    }



    private RectTransform Box(Transform parent,string name,Vector2 position,Vector2 size)

    {

        var obj=new GameObject(name,typeof(RectTransform));obj.transform.SetParent(parent,false);

        var rect=obj.GetComponent<RectTransform>();rect.anchoredPosition=position;rect.sizeDelta=size;return rect;

    }

    private Text Label(Transform parent,string value,Vector2 position,Vector2 size,int sizeText)

    {

        var text=Box(parent,value,position,size).gameObject.AddComponent<Text>();

        text.font=font;text.text=value;text.fontSize=sizeText;text.alignment=TextAnchor.MiddleCenter;

        text.color=new Color(1,.92f,.73f);text.raycastTarget=false;

        var shadow=text.gameObject.AddComponent<Shadow>();shadow.effectDistance=new Vector2(2,-2);

        return text;

    }

    private Button MakeButton(Transform parent,string label,Vector2 position,Vector2 size,Action action)

    {

        var rect=Box(parent,label,position,size);

        rect.gameObject.AddComponent<Image>().color=Color.clear;

        var art=Box(rect,"Khung đáp án",Vector2.zero,size).gameObject.AddComponent<RawImage>();

        art.texture=Resources.Load<Texture2D>("LiveStream/Cultivation/Quiz/AnswerFrame");

        art.uvRect=new Rect(0,.15f,1,.7f);

        art.raycastTarget=false;

        var button=rect.gameObject.AddComponent<Button>();

        button.transition=Selectable.Transition.None;

        button.onClick.AddListener(()=>action());

        Label(rect,label,Vector2.zero,size-new Vector2(32,12),34);

        return button;

    }

    private void ShowQuestion()

    {

        if(rulesPanel!=null)rulesPanel.gameObject.SetActive(false);

        if(rankingBoard!=null && !finished)rankingBoard.gameObject.SetActive(false);

        if(questions==null||questions.Length==0){questionText.text="Chưa có câu hỏi";return;}

        var q=questions[current];revealing=false;submitted.Clear();

        answerTimes.Clear();

        questionOpened=Time.unscaledTime;lastTick=-1;

        if(questionSound!=null)soundSource.PlayOneShot(questionSound);

        questionEnds=questionOpened+60;

        result.text="Bình luận A, B, C hoặc D · Chỉ tính đáp án đầu tiên";

        questionText.text=q.text;

        for(int i=0;i<4;i++)

        {

            choices[i].gameObject.SetActive(true);

            choices[i].interactable=false;

            choices[i].image.color=Color.clear;

            choices[i].GetComponentInChildren<RawImage>().color=Color.white;

            choices[i].GetComponentInChildren<Text>().text=((char)('A'+i))+". "+(q.answers!=null&&i<q.answers.Length?q.answers[i]:"");

        }

    }

    private void Reveal()

    {

        if(revealSound!=null)soundSource.PlayOneShot(revealSound);

        revealing=true;revealEnds=Time.unscaledTime+20;

        var q=questions[current];

        foreach(var pair in submitted)

            if(pair.Value==q.correct)

            {

                scores.TryGetValue(pair.Key,out int score);scores[pair.Key]=score+1;

                correctTimes.TryGetValue(pair.Key,out double total);

                correctTimes[pair.Key]=total+answerTimes[pair.Key];

            }

        choices[q.correct].GetComponentInChildren<RawImage>().color=new Color(.35f,1,.55f);

        var fastest=submitted.Where(pair=>pair.Value==q.correct)

            .OrderBy(pair=>answerTimes[pair.Key]).ThenBy(pair=>pair.Key,StringComparer.OrdinalIgnoreCase)

            .Select(pair=>pair.Key).FirstOrDefault();

        string answerSummary="Đáp án đúng: "+(char)('A'+q.correct)+" · "+submitted.Count+" người trả lời";

        if(fastest!=null)

        {

            string playerName=roster.TryGetValue(fastest,out var player)?player.displayName:fastest;

            result.text=answerSummary+"\nĐúng và nhanh nhất: "+playerName+" · "+answerTimes[fastest].ToString("0.00")+" giây";

        }

        else result.text=answerSummary+"\nChưa có ai trả lời đúng";

        result.rectTransform.sizeDelta=new Vector2(560,140);

        var top=scores.OrderByDescending(pair=>pair.Value).ThenBy(pair=>correctTimes[pair.Key]).ThenBy(pair=>pair.Key,StringComparer.OrdinalIgnoreCase).Take(10).ToArray();

        ranking.text=string.Join("\n",top.Select((pair,index)=>

            (index+1)+". "+(roster.TryGetValue(pair.Key,out var state)?state.displayName:pair.Key)+" — "+pair.Value+"đ · "+correctTimes[pair.Key].ToString("0.0")+"s"));

        if(current==questions.Length-1)StartCoroutine(FinishPresentation());

    }

    private IEnumerator FinishPresentation()

    {

        finished=true;

        if(revealSound!=null)soundSource.PlayOneShot(revealSound);

        if(musicSource!=null)musicSource.volume=.12f;

        timer.text="ĐÃ KẾT THÚC";

        questionText.text="Cảm ơn các đạo hữu đã tham gia!";

        foreach(var button in choices)button.gameObject.SetActive(false);

        rulesPanel.gameObject.SetActive(false);

        rankingBoard.gameObject.SetActive(true);

        Vector2 from=rankingBoard.anchoredPosition;

        rankingBoard.SetAsLastSibling();

        float began=Time.unscaledTime;

        while(Time.unscaledTime-began<1)

        {

            float t=Mathf.SmoothStep(0,1,Time.unscaledTime-began);

            rankingBoard.anchoredPosition=Vector2.Lerp(from,new Vector2(0,-80),t);

            rankingBoard.localScale=Vector3.one*Mathf.Lerp(1,2.2f,t);

            yield return null;

        }

        rankingBoard.anchoredPosition=new Vector2(0,-80);

        rankingBoard.localScale=Vector3.one*2.2f;

        StartCoroutine(CelebrationFireworks());

    }



    private IEnumerator CelebrationFireworks()

    {

        sparkTexture=new Texture2D(24,24,TextureFormat.RGBA32,false);

        for(int y=0;y<24;y++)for(int x=0;x<24;x++)

        {

            float distance=Vector2.Distance(new Vector2(x,y),new Vector2(11.5f,11.5f))/11.5f;

            sparkTexture.SetPixel(x,y,new Color(1,1,1,Mathf.Pow(Mathf.Clamp01(1-distance),2)));

        }

        sparkTexture.Apply(false,true);

        var layer=Box(rankingBoard.parent,"Pháo hoa",Vector2.zero,new Vector2(1080,1920));

        layer.SetAsLastSibling();

        const int burstCount=4, sparksPerBurst=32;

        var sparks=new RawImage[burstCount*sparksPerBurst];

        var centers=new Vector2[burstCount];

        var starts=new float[burstCount];

        var colors=new Color[burstCount];

        for(int burst=0;burst<burstCount;burst++)starts[burst]=Time.unscaledTime+burst*.55f;

        for(int i=0;i<sparks.Length;i++)

        {

            sparks[i]=Box(layer,"Tia pháo hoa",Vector2.zero,new Vector2(20,20)).gameObject.AddComponent<RawImage>();

            sparks[i].texture=sparkTexture;sparks[i].raycastTarget=false;

        }

        while(finished)

        {

            for(int burst=0;burst<burstCount;burst++)

            {

                float age=Time.unscaledTime-starts[burst];

                if(age<0)

                {

                    for(int j=0;j<sparksPerBurst;j++)sparks[burst*sparksPerBurst+j].enabled=false;

                    continue;

                }

                if(age>=2.4f || centers[burst]==Vector2.zero)

                {

                    starts[burst]=Time.unscaledTime;age=0;

                    centers[burst]=new Vector2(UnityEngine.Random.Range(-460,460),UnityEngine.Random.Range(-550,650));

                    colors[burst]=Color.HSVToRGB(UnityEngine.Random.value,.75f,1);

                }

                for(int j=0;j<sparksPerBurst;j++)

                {

                    var spark=sparks[burst*sparksPerBurst+j];spark.enabled=true;

                    float angle=j*Mathf.PI*2/sparksPerBurst;

                    float speed=100+(j%3)*45;

                    spark.rectTransform.anchoredPosition=centers[burst]+

                        new Vector2(Mathf.Cos(angle)*speed*age,Mathf.Sin(angle)*speed*age-55*age*age);

                    var tint=colors[burst];tint.a=Mathf.Clamp01(1-age/2.4f);spark.color=tint;

                    spark.rectTransform.sizeDelta=Vector2.one*Mathf.Lerp(24,4,age/2.4f);

                }

            }

            yield return null;

        }

    }



    private void RecordAnswer(string id,string text)

    {

        if(replayingPending||!started||finished||revealing||Time.unscaledTime>=questionEnds||submitted.ContainsKey(id))return;

        string value=text.Trim().ToUpperInvariant();

        if(value.Length==1&&value[0]>='A'&&value[0]<='D')

        {

            submitted[id]=value[0]-'A';

            answerTimes[id]=Math.Max(0,Time.unscaledTime-questionOpened);

        }

    }

    private IEnumerator LoadRoster()

    {

        string path=Path.Combine(Application.persistentDataPath,"cultivation-server.json");

        if(!File.Exists(path)){result.text="Chưa có cấu hình kết nối tông môn.";yield break;}

        Config config;

        try{config=JsonUtility.FromJson<Config>(File.ReadAllText(path));}

        catch(Exception){result.text="Cấu hình kết nối không hợp lệ.";yield break;}

        while(true)

        {

            using(var request=new UnityWebRequest(config.url.TrimEnd('/')+"/sync/"+sect,"POST"))

            {

                request.uploadHandler=new UploadHandlerRaw(System.Text.Encoding.UTF8.GetBytes("{}"));

                request.downloadHandler=new DownloadHandlerBuffer();request.timeout=10;

                request.SetRequestHeader("Content-Type","application/json");

                request.SetRequestHeader("Authorization","Bearer "+config.token);

                yield return request.SendWebRequest();

                if(request.result==UnityWebRequest.Result.Success)

                {

                    var data=JsonUtility.FromJson<Roster>(request.downloadHandler.text);

                    roster.Clear();

                    if(data.disciples!=null)foreach(var player in data.disciples)roster[player.userId]=player;

                    replayingPending=true;

                    foreach(var pair in new Dictionary<string,string>(pending))OnComment(pair.Key,"",pair.Value);

                    replayingPending=false;

                    pending.Clear();

                }

            }

            yield return new WaitForSecondsRealtime(15);

        }

    }

    private void OnComment(string id,string name,string text)

    {

        if(string.Equals(text?.Trim(),"bxh",StringComparison.OrdinalIgnoreCase))

        {

            rulesPanel.gameObject.SetActive(false);

            rankingBoard.gameObject.SetActive(true);

            rankingBoard.anchoredPosition=Vector2.zero;

            rankingBoard.localScale=Vector3.one*2.65f;

            rankingBoard.SetAsLastSibling();

            rankingUntil=Time.unscaledTime+10;

        }

        if(string.Equals(text?.Trim(),"qua",StringComparison.OrdinalIgnoreCase))

        {

            if(!finished)rankingBoard.gameObject.SetActive(false);

            rulesUntil=Time.unscaledTime+10;

            rulesPanel.gameObject.SetActive(true);

            rulesPanel.SetAsLastSibling();

        }

        id=id?.Trim().TrimStart('@');

        if(string.IsNullOrEmpty(id))return;

        if(!roster.TryGetValue(id,out var player)){if(pending.Count<500)pending[id]=text;return;}

        if(!guests.TryGetValue(id,out var guest))

        {

            guest=new Guest();

            guest.root=Box(stage,player.displayName,new Vector2(UnityEngine.Random.Range(-390,390),400),new Vector2(195,225));

            var image=guest.root.gameObject.AddComponent<Image>();

            image.sprite=CultivationAppearances.Outfit(player) ?? GameResources.Load<Sprite>(CultivationAppearances.ResourcePath(player.appearance,player.realm,sect=="huyetkhe"));

            image.preserveAspect=true;image.raycastTarget=false;

            var equipment=guest.root.gameObject.AddComponent<CultivationQuizPortrait>();

            equipment.Initialize(image,player);

            var nameplate=Box(guest.root,"Bảng tên",new Vector2(0,145),new Vector2(270,44));

            var plate=nameplate.gameObject.AddComponent<RawImage>();

            plate.texture=GameResources.Load<Texture2D>("Shared/Cultivation/DiscipleNameplate");

            plate.raycastTarget=false;

            Label(nameplate,player.displayName,Vector2.zero,new Vector2(235,38),24);

            guest.bubble=Box(guest.root,"Bong bóng chat",new Vector2(0,225),new Vector2(260,100));

            guest.bubble.gameObject.AddComponent<Image>().color=new Color(.02f,.08f,.12f,.95f);

            guest.chat=Label(guest.bubble,"",Vector2.zero,new Vector2(240,90),22);

            guests[id]=guest;StartCoroutine(Drop(guest));

        }

        RecordAnswer(id,text);

        guest.chat.text=text;guest.bubble.gameObject.SetActive(true);

        guest.until=Time.unscaledTime+2.2f;

    }

    private IEnumerator Drop(Guest guest)

    {

        Vector2 from=guest.root.anchoredPosition;

        Vector2 to=new Vector2(from.x,UnityEngine.Random.Range(-45,95));

        float start=Time.unscaledTime;

        while(Time.unscaledTime-start<.65f)

        {

            float t=(Time.unscaledTime-start)/.65f;guest.root.anchoredPosition=Vector2.Lerp(from,to,t*t);

            yield return null;

        }

        guest.root.anchoredPosition=to;StartCoroutine(FloatGuest(guest,to));guest.until=Mathf.Max(guest.until,Time.unscaledTime+1.5f);

    }

    private IEnumerator FloatGuest(Guest guest,Vector2 origin)

    {

        float phase=UnityEngine.Random.Range(0,Mathf.PI*2);

        while(guest.root!=null)

        {

            guest.root.anchoredPosition=origin+Vector2.up*(Mathf.Sin(Time.unscaledTime*1.6f+phase)*9);

            yield return null;

        }

    }

    private void Update()

    {

        if(!leaving && Application.isFocused && Keyboard.current?.f7Key.wasPressedThisFrame==true &&

            Application.CanStreamedLevelBeLoaded("LinhKheTong"))

        {

            leaving=true;

            SceneManager.LoadSceneAsync("LinhKheTong",LoadSceneMode.Single);

            return;

        }

        if(Application.isFocused && Keyboard.current?.qKey.wasPressedThisFrame==true)

            OnComment("simulation:quiz-rules","Giả lập","qua");

        if(!finished && rankingBoard!=null && rankingBoard.gameObject.activeSelf && Time.unscaledTime>=rankingUntil)

            rankingBoard.gameObject.SetActive(false);

        if(rulesPanel!=null && rulesPanel.gameObject.activeSelf && Time.unscaledTime>=rulesUntil)

            rulesPanel.gameObject.SetActive(false);

        foreach(var guest in guests.Values)

            if(guest.bubble.gameObject.activeSelf&&Time.unscaledTime>=guest.until)guest.bubble.gameObject.SetActive(false);

        if(!started)

        {

            if(Application.isFocused &&

                (Keyboard.current?.enterKey.wasPressedThisFrame==true ||

                 Keyboard.current?.numpadEnterKey.wasPressedThisFrame==true))

            {

                started=true;

                ShowQuestion();

                return;

            }

            var remaining=startsAt-DateTimeOffset.UtcNow;

            if(remaining.TotalSeconds>0)

            {

                int seconds=(int)Math.Ceiling(remaining.TotalSeconds);

                timer.text="KHAI CUỘC 21:00 · "+(seconds/3600).ToString("D2")+":"+(seconds/60%60).ToString("D2")+":"+(seconds%60).ToString("D2");

            }

            else {started=true;ShowQuestion();}

            return;

        }

        if(finished)return;

        if(!revealing)

        {

            int seconds=Mathf.Max(0,Mathf.CeilToInt(questionEnds-Time.unscaledTime));

            timer.text="CÂU "+(current+1)+"/"+questions.Length+" · "+(seconds/60).ToString("D2")+":"+(seconds%60).ToString("D2");

            if(seconds>0 && seconds<=5 && seconds!=lastTick)

            {

                lastTick=seconds;

                if(tickSound!=null)soundSource.PlayOneShot(tickSound,.6f);

            }

            if(seconds==0)Reveal();

        }

        else

        {

            int pauseSeconds=Mathf.Max(0,Mathf.CeilToInt(revealEnds-Time.unscaledTime));

            timer.text=current+1>=questions.Length?"ĐÃ HOÀN THÀNH":"CÂU TIẾP THEO SAU · "+(pauseSeconds/60).ToString("D2")+":"+(pauseSeconds%60).ToString("D2");

            if(Time.unscaledTime<revealEnds)return;

            current++;

            if(current>=questions.Length)

            {

                finished=true;timer.text="ĐÃ KẾT THÚC";questionText.text="Cảm ơn các đạo hữu đã tham gia!";

                foreach(var button in choices)button.gameObject.SetActive(false);

            }

            else ShowQuestion();

        }

    }

    private void OnDestroy(){if(chat!=null)chat.CommentReceived-=OnComment;if(sparkTexture!=null)Destroy(sparkTexture);}

}

