using UnityEngine;

[DefaultExecutionOrder(-10000)]
public sealed class GameCursor : MonoBehaviour
{
    private static GameCursor sInstance;
    private bool mFocused;
    private bool mApplicationPaused;
    private bool mReleasedManually;
    private bool mWasGameplay;
    private int mCaptureFrame;
    private FrontEndController mFrontend;
    private MessageBoxController mMessages;

    public static bool CanUseMouse
    {
        get { return HasMouseCapture && !IsOverwatchView(); }
    }

    public static bool CanUseOverwatchMouse
    {
        get { return HasMouseCapture && IsOverwatchView(); }
    }

    private static bool HasMouseCapture
    {
        get { return sInstance != null && sInstance.WantsCapture() &&
            Cursor.lockState == CursorLockMode.Locked && Time.frameCount > sInstance.mCaptureFrame; }
    }

    private static bool IsOverwatchView()
    {
        OverwatchController overwatch = OverwatchController.Instance;
        CameraManager cameras = CameraManager.Instance;
        return overwatch != null && overwatch.Active && overwatch.OverwatchLC != null &&
            cameras != null && cameras.ActiveCamera == CameraManager.ActiveCameraType.StrategyCamera &&
            cameras.StrategyCameraController.CurrentCameraBase == overwatch.OverwatchLC;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
#if UNITY_STANDALONE || UNITY_EDITOR
        if (sInstance == null) new GameObject("Desktop cursor").AddComponent<GameCursor>();
#endif
    }

    private void Awake()
    {
        if (sInstance != null && sInstance != this) { Destroy(gameObject); return; }
        sInstance = this;
        mFocused = Application.isFocused;
        DontDestroyOnLoad(gameObject);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.update += EditorTick;
#endif
        Apply();
    }

    private bool IsGameplay()
    {
        GameController game = GameController.Instance;
        CameraManager cameras = CameraManager.Instance;
        if (game == null || !game.IsReady || !game.GameplayStarted ||
            game.IsPaused || CinematicHelper.IsInCinematic ||
            (TimeManager.instance != null && TimeManager.instance.GlobalTimeState == TimeManager.State.IngamePaused) ||
            cameras == null || cameras.IsSwitching) return false;
        bool overwatchActive = OverwatchController.Instance != null && OverwatchController.Instance.Active;
        if (overwatchActive ? !IsOverwatchView() :
            !game.IsFirstPerson || cameras.ActiveCamera != CameraManager.ActiveCameraType.PlayCamera) return false;
        if (mFrontend == null) mFrontend = FindObjectOfType<FrontEndController>();
        if (mMessages == null) mMessages = FindObjectOfType<MessageBoxController>();
        return (mFrontend == null || mFrontend.ActiveScreen == ScreenID.None) &&
            (mMessages == null || !mMessages.IsAnyMessageActive);
    }

    private bool WantsCapture()
    {
#if UNITY_EDITOR
        if (!UnityEditor.EditorApplication.isPlaying || UnityEditor.EditorApplication.isPaused) return false;
#endif
        return mFocused && !mApplicationPaused && !mReleasedManually && IsGameplay();
    }

    private void Update()
    {
#if UNITY_STANDALONE || UNITY_EDITOR
        bool gameplay = IsGameplay();
        if (gameplay != mWasGameplay) { mReleasedManually = false; mWasGameplay = gameplay; }
        GameController game = GameController.Instance;
        if (mFocused && Input.GetKeyDown(KeyCode.Escape) && game != null && game.IsReady &&
            game.GameplayStarted && !CinematicHelper.IsInCinematic &&
            (mFrontend == null || mFrontend.ActiveScreen == ScreenID.None || mFrontend.ActiveScreen == ScreenID.Pause) &&
            (mMessages == null || !mMessages.IsAnyMessageActive)) game.TogglePause();
        if (mFocused && gameplay && Input.GetKeyDown(KeyCode.Tab)) mReleasedManually = !mReleasedManually;
        Apply();
#endif
    }

    private void LateUpdate() { Apply(); }
    private void Apply() { SetCursor(WantsCapture()); }

    private void SetCursor(bool capture)
    {
#if UNITY_STANDALONE || UNITY_EDITOR
        CursorLockMode mode = capture ? CursorLockMode.Locked : CursorLockMode.None;
        if (Cursor.lockState != mode)
        {
#if UNITY_EDITOR
            if (capture)
            {
#if UNITY_2018_2_OR_NEWER
                AllowEditorCursorLock();
#else
                UnityEditor.Unsupported.SetAllowCursorLock(true);
#endif
                UnityEditor.Unsupported.SetAllowCursorHide(true);
            }
#endif
            Cursor.lockState = mode;
            if (capture) mCaptureFrame = Time.frameCount;
        }
        if (Cursor.visible != !capture) Cursor.visible = !capture;
#endif
    }

#if UNITY_EDITOR && UNITY_2018_2_OR_NEWER
    // Unity 2018.2 made Unsupported.SetAllowCursorLock internal and gave it a "reason" argument.
    // Clearing the reason "Other" is what the old SetAllowCursorLock(true) did (it undoes the editor's Escape).
    private static System.Reflection.MethodInfo sAllowCursorLock;
    private static object[] sAllowCursorLockArgs;

    private static void AllowEditorCursorLock()
    {
        if (sAllowCursorLock == null)
        {
            System.Reflection.MethodInfo method = typeof(UnityEditor.Unsupported).GetMethod("SetAllowCursorLock",
                System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            if (method == null) return;
            System.Reflection.ParameterInfo[] parameters = method.GetParameters();
            if (parameters.Length == 1) sAllowCursorLockArgs = new object[] { true };
            else if (parameters.Length == 2) sAllowCursorLockArgs = new object[] { true, System.Enum.Parse(parameters[1].ParameterType, "Other") };
            else return;
            sAllowCursorLock = method;
        }
        sAllowCursorLock.Invoke(null, sAllowCursorLockArgs);
    }
#endif

#if UNITY_EDITOR
    private void EditorTick()
    {
        if (!UnityEditor.EditorApplication.isPlaying || UnityEditor.EditorApplication.isPaused) SetCursor(false);
    }
#endif
    private void OnApplicationFocus(bool focused) { mFocused = focused; Apply(); }
    private void OnApplicationPause(bool paused) { mApplicationPaused = paused; Apply(); }
    private void OnDisable() { if (sInstance == this) SetCursor(false); }
    private void OnDestroy()
    {
        if (sInstance != this) return;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.update -= EditorTick;
#endif
        sInstance = null;
        SetCursor(false);
    }
}
