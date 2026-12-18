using System.Collections;
using TMPro;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.Serialization;
using UnityEngine;

public class PracticeSceneLoader : HaiMonoBehaviour
{
    [Header("Loading UI")]
    [SerializeField] protected GameObject loadingPanel;
    [SerializeField] protected CanvasGroup loadingCanvasGroup;
    [SerializeField] protected Slider progressSlider;
    [SerializeField] protected TextMeshProUGUI progressText;
    protected static PracticeSceneLoader instance;
    [Header("Loading Setting")]
    [FormerlySerializedAs("miniumLoadingDuration")]
    [SerializeField, Min(0f)] protected float minimumLoadingDuration = 1f;
    [Header("Fade Setting")]
    [SerializeField, Min(0f)] protected float fadeDuration = 0.35f;
    public static PracticeSceneLoader Instance => instance;
    protected bool isLoading;
    protected bool IsLoading => isLoading;
    protected override void Awake()
    {
        base.Awake();

        if(instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;// vì khi instance null thì nó chọn hiện tại nên là this và kể từ đó destroy những object sau

        DontDestroyOnLoad(gameObject);
    }

    protected virtual void OnDestroy()
    {
        if (instance == this)
        {
            instance = null;
        }
    }
    protected override void Start()
    {
        base.Start();

        isLoading = false;
        
        InitializeLoadingUI();
    }
    protected void InitializeLoadingUI()
    {
        RefreshLoadingUI(0f);

        if(loadingCanvasGroup != null)
        {
            loadingCanvasGroup.alpha = 0f;
            loadingCanvasGroup.interactable = false;
            loadingCanvasGroup.blocksRaycasts = false;
        }
        SetLoadingPanelActive(false);
    }
    public bool LoadScene(string sceneName)
    {
        if(isLoading) return false;

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError($"{name}: Scene name is empty.", this);
            return false;
        }
        StartCoroutine(LoadSceneRoutine(sceneName));
        return true;
    }
    protected IEnumerator FadeLoadingPanelIn()
    {
        if(loadingCanvasGroup == null)
        {
            yield break;
        }
        loadingCanvasGroup.alpha = 0f;
        loadingCanvasGroup.interactable = true;
        loadingCanvasGroup.blocksRaycasts = true;

        if(fadeDuration <= 0f)
        {
            loadingCanvasGroup.alpha = 0f;
            yield break;
        }
        float elapsedTime = 0f;

        while(elapsedTime < fadeDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            float fadeProgress = Mathf.Clamp01(elapsedTime / fadeDuration);

            loadingCanvasGroup.alpha = fadeProgress;
            yield return null;
        }
        loadingCanvasGroup.alpha = 1f;
    }
    protected IEnumerator FadeLoadingPanelOut()
    {
        if(loadingCanvasGroup == null) yield break;

        loadingCanvasGroup.alpha = 1f;

        if(fadeDuration <= 0f)
        {
            loadingCanvasGroup.alpha = 0f;
            yield break;
        }
        float elapsedTime = 0f;
        while(elapsedTime < fadeDuration)
        {
            elapsedTime += Time.unscaledDeltaTime;
            float fadeProgress = Mathf.Clamp01(elapsedTime / fadeDuration);

            loadingCanvasGroup.alpha = 1f - fadeProgress;// này là fade out nên cần ngược lại
            yield return null;
        }
        loadingCanvasGroup.alpha = 0f;
    }
    protected IEnumerator LoadSceneRoutine(string sceneName)
    {
        isLoading = true;

        Time.timeScale = 1f;
        SetLoadingPanelActive(true);
        RefreshLoadingUI(0f);
        yield return FadeLoadingPanelIn();//chờ fade in hoàn thành sau đó mới tiếp tục load scene

        float loadingStartTime = Time.unscaledTime;

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName);

        if(loadOperation == null)
        {
            Debug.LogError($"{name}: Cannot load scene {sceneName}", this);

            CompleteLoading();
            yield break;
        }

        loadOperation.allowSceneActivation = false;

        while (!loadOperation.isDone)
        {
            float sceneProgress = Mathf.Clamp01(loadOperation.progress / 0.9f);//kẹp hoặc giới hạn 1 giá trị vào 1 khoảng nhất định

            float elapsedLoadingTime = Time.unscaledTime - loadingStartTime;//time.unscaledTime là số giây đã trôi qua kể từ khi game bắt đầu những ko ảnh hưởng bởi time.timescale 
            float timeProgress = 1f;

            if(minimumLoadingDuration > 0f)
            {
                timeProgress = Mathf.Clamp01(elapsedLoadingTime / minimumLoadingDuration);
            }

            float displayProgress = Mathf.Min(sceneProgress, timeProgress);//ta ko muốn UI chạy nhanh hơn điều kiện còn chậm
            

            RefreshLoadingUI(displayProgress);

            bool sceneIsReady = loadOperation.progress >= 0.9f;
            bool minimumTimeComplete = elapsedLoadingTime >= minimumLoadingDuration;

            if(sceneIsReady && minimumTimeComplete)
            {
                RefreshLoadingUI(1f);
                loadOperation.allowSceneActivation = true;
            }
            yield return null;//cái này mà nằm ngoài thì sẽ bị vòng lặp vô hạn
        }
        yield return FadeLoadingPanelOut();
        CompleteLoading();
    }
    protected void CompleteLoading()
    {
        isLoading = false;

        if(loadingCanvasGroup != null)
        {
            loadingCanvasGroup.alpha = 0f;
            loadingCanvasGroup.interactable = false;
            loadingCanvasGroup.blocksRaycasts = false;
        }
        SetLoadingPanelActive(false);
    }
    protected void RefreshLoadingUI(float progress)
    {
        float validProgress = Mathf.Clamp01(progress);

        if(progressSlider != null)
        {
            progressSlider.value = validProgress;
        }
        if(progressText != null)
        {
            int percentage = Mathf.RoundToInt(validProgress * 100f);

            progressText.text = $"Loading ... {percentage}%";
        }
    }
    protected void SetLoadingPanelActive(bool isActive)
    {
        if(loadingPanel == null) return;

        loadingPanel.SetActive(isActive);
    }
}

