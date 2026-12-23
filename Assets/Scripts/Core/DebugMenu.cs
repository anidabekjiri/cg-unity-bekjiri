using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Small in-game debug menu (bonus [B]).
///   F1 – show / hide the menu (FPS counter)
///   F2 – shadows on / off
///   F3 – post-processing on / off
///   F4 – skip 30 seconds of the day (to test the sunset quickly)
/// </summary>
public class DebugMenu : MonoBehaviour
{
    public GameObject panel;
    public Text text;
    public Light sun;
    public UniversalAdditionalCameraData cameraData;

    float smoothedDeltaTime = 0.016f;

    void Start()
    {
        panel.SetActive(false);
    }

    void Update()
    {
        // Smoothed frame time -> stable FPS number (unscaled, so it also works while paused).
        smoothedDeltaTime = Mathf.Lerp(smoothedDeltaTime, Time.unscaledDeltaTime, 0.05f);

        Keyboard kb = Keyboard.current;
        if (kb == null) return;

        if (kb.f1Key.wasPressedThisFrame) panel.SetActive(!panel.activeSelf);
        if (kb.f2Key.wasPressedThisFrame)
            sun.shadows = sun.shadows == LightShadows.None ? LightShadows.Soft : LightShadows.None;
        if (kb.f3Key.wasPressedThisFrame)
            cameraData.renderPostProcessing = !cameraData.renderPostProcessing;
        if (kb.f4Key.wasPressedThisFrame)
            GameManager.Instance.SkipTime(30f);

        if (panel.activeSelf)
        {
            float fps = 1f / smoothedDeltaTime;
            text.text = "FPS  " + fps.ToString("0") + "   (" + (smoothedDeltaTime * 1000f).ToString("0.0") + " ms)\n" +
                        "F2  Shadows: " + (sun.shadows != LightShadows.None ? "ON" : "OFF") + "\n" +
                        "F3  Post-processing: " + (cameraData.renderPostProcessing ? "ON" : "OFF") + "\n" +
                        "F4  Skip 30 seconds";
        }
    }
}
