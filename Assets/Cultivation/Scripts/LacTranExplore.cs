using Cultivation.Expedition;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Camera))]
public sealed class LacTranExplore : MonoBehaviour
{
    private Camera mapCamera;
    private SpriteRenderer body;
    private Vector2 destination = new Vector2(0, 17);

    void Start()
    {
        mapCamera = GetComponent<Camera>();
        mapCamera.orthographicSize = 14;
        var avatar = new GameObject("Tu sĩ", typeof(SpriteRenderer));
        body = avatar.GetComponent<SpriteRenderer>();
        var state = MobileServantArea.CurrentProfile?.character;
        string gender = state?.Gender == 1 ? "Female" : "Male";
        body.sprite = (state == null ? null : CultivationAppearances.Outfit(state))
                   ?? GameResources.Load<Sprite>($"Mobile/Characters/LinhKhe/LinhKhe-{gender}-LuyenKhi");
        if (body.sprite)
            body.transform.localScale = Vector3.one * (2f / Mathf.Max(.01f, body.sprite.bounds.size.y));
        body.transform.position = new Vector3(destination.x, destination.y, -1);
        FollowCamera();

        if (EventSystem.current == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        var hud = new GameObject("Lac Tran HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        hud.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = hud.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(430, 932);
        var safe = new GameObject("Safe Area", typeof(RectTransform), typeof(MobileSafeArea));
        safe.transform.SetParent(hud.transform,false);
        var back = MobileExpeditionMapPicker.AddButton((RectTransform)safe.transform, "Quay lại",
            new Vector2(70,-38), new Vector2(112,38), () => SceneManager.LoadSceneAsync(MobileServantArea.SceneName));
        var backRect = (RectTransform)back.transform;
        backRect.anchorMin = backRect.anchorMax = Vector2.up;
    }

    void Update()
    {
        if (!body) return;
        var touch = Touchscreen.current?.primaryTouch;
        if (touch != null && touch.press.wasPressedThisFrame)
        {
            int id = touch.touchId.ReadValue();
            if (!EventSystem.current || !EventSystem.current.IsPointerOverGameObject(id))
                SetDestination(touch.position.ReadValue());
        }
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame &&
                 (!EventSystem.current || !EventSystem.current.IsPointerOverGameObject()))
            SetDestination(Mouse.current.position.ReadValue());

        var p = (Vector2)body.transform.position;
        body.transform.position = (Vector3)Vector2.MoveTowards(p, destination, 9 * Time.deltaTime) + Vector3.back;
        body.sortingOrder = ExpeditionTerrain.DepthOrder(body.transform.position.y) + 1;
        FollowCamera();
    }

    private void SetDestination(Vector2 screen)
    {
        Vector2 p = mapCamera.ScreenToWorldPoint(new Vector3(screen.x,screen.y,-mapCamera.transform.position.z));
        destination = new Vector2(Mathf.Clamp(p.x,-LacTranTerrain.Width/2+1,LacTranTerrain.Width/2-1),
            Mathf.Clamp(p.y,1,LacTranTerrain.Length-1));
    }

    private void FollowCamera()
    {
        var p = body.transform.position;
        float vertical = mapCamera.orthographicSize;
        float horizontal = vertical * mapCamera.aspect;
        mapCamera.transform.position = new Vector3(
            Mathf.Clamp(p.x,-LacTranTerrain.Width/2+horizontal,LacTranTerrain.Width/2-horizontal),
            Mathf.Clamp(p.y,vertical,LacTranTerrain.Length-vertical), -10);
    }
}
