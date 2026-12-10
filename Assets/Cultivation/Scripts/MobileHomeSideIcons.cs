using UnityEngine;
using UnityEngine.UI;
[ExecuteAlways,DisallowMultipleComponent]
public sealed class MobileHomeSideIcons:MonoBehaviour {
 public RectTransform shop,mentorship,expedition;
 [SerializeField] private Button shortcutsToggle;
 private RectTransform arena, rankings;
 [SerializeField, Min(.01f)] private float shortcutsSlideDuration = .28f;
 private bool shortcutsVisible;
 [SerializeField, Min(.01f)] private float shortcutsTurnDuration = .12f;
 [SerializeField, Range(0, 45)] private float shortcutsTurnAngle = 25f;
 [SerializeField, Range(0, 1)] private float shortcutsTurnStartOfSlide = .55f;
 private float shortcutsElapsed;
 private Quaternion shortcutsRestRotation;
 private readonly CanvasGroup[] shortcutGroups = new CanvasGroup[5];
 void Awake()
 {
     if (!Application.isPlaying) return;
     if(expedition&&expedition.TryGetComponent<Button>(out var button))
         button.onClick.AddListener(OpenExpedition);
     var panels = MobileCompetitionPanel.Create(transform.parent.parent ?? transform.parent);
     arena = CreateIcon("Arena", "Đấu Trường", panels.OpenArena);
     rankings = CreateIcon("Rankings", "BXH", panels.OpenRankings);
     if (shortcutsToggle)
     {
         originalToggleSize = ToggleRect.sizeDelta;
         shortcutsRestRotation = ToggleRect.localRotation;
         shortcutsToggle.onClick.AddListener(ToggleShortcuts);
         shortcutGroups[0] = PrepareShortcut(arena);
         shortcutGroups[1] = PrepareShortcut(rankings);
         shortcutGroups[2] = PrepareShortcut(expedition);
         shortcutGroups[3] = PrepareShortcut(shop);
         shortcutGroups[4] = PrepareShortcut(mentorship);
     }
 }
 private void ToggleShortcuts()
 {
     shortcutsVisible = !shortcutsVisible;
     if (!shortcutsVisible)
         foreach (var group in shortcutGroups)
             if (group) SetShortcutInput(group, false);
 }

 private static CanvasGroup PrepareShortcut(RectTransform icon)
 {
     if (!icon) return null;
     var group = icon.GetComponent<CanvasGroup>();
     if (!group) group = icon.gameObject.AddComponent<CanvasGroup>();
     group.alpha = 0;
     SetShortcutInput(group, false);
     icon.gameObject.SetActive(false);
     return group;
 }

 private static void SetShortcutInput(CanvasGroup group, bool enabled)
 {
     group.interactable = enabled;
     group.blocksRaycasts = enabled;
 }

 private void AnimateShortcuts()
 {
     var toggle = ToggleRect;
     if (!toggle) return;
     float turn = Mathf.Max(.01f, shortcutsTurnDuration);
     float slide = Mathf.Max(.01f, shortcutsSlideDuration);
     float slideStart = turn * Mathf.Clamp01(shortcutsTurnStartOfSlide);
     float slideEnd = slideStart + slide;
     float total = Mathf.Max(turn, slideEnd);
     float targetElapsed = shortcutsVisible ? total : 0;
     if (shortcutsElapsed == targetElapsed) return;
     shortcutsElapsed = Mathf.MoveTowards(shortcutsElapsed, targetElapsed, Time.unscaledDeltaTime);
     float rotation = Mathf.SmoothStep(0, shortcutsTurnAngle, Mathf.Clamp01(shortcutsElapsed / turn));
     toggle.localRotation = shortcutsRestRotation * Quaternion.Euler(0, 0, -rotation);
     float progress = shortcutsElapsed >= slideEnd ? 1 : Mathf.Clamp01((shortcutsElapsed - slideStart) / slide);
     float eased = Mathf.SmoothStep(0, 1, progress);
     foreach (var group in shortcutGroups)
     {
         if (!group) continue;
         var icon = (RectTransform)group.transform;
         // Place supplies the open position each frame, including after an orientation change.
         var closedPosition = toggle.anchoredPosition + new Vector2(
             icon.rect.width * .5f, icon.rect.height * (UseDesktopLayout ? .5f : -.5f));
         icon.anchoredPosition = Vector2.LerpUnclamped(closedPosition, icon.anchoredPosition, eased);
         group.alpha = eased;
         SetShortcutInput(group, shortcutsVisible && progress >= 1);
         bool visible = progress > 0;
         if (icon.gameObject.activeSelf != visible) icon.gameObject.SetActive(visible);
     }
 }

 private RectTransform ToggleRect => shortcutsToggle ? (RectTransform)shortcutsToggle.transform : null;

 private RectTransform CreateIcon(string key, string caption, UnityEngine.Events.UnityAction action)
 {
     var root = new GameObject(key + " Icon", typeof(RectTransform), typeof(Image), typeof(Button));
     var rect = (RectTransform)root.transform;
     rect.SetParent(transform, false);
     rect.sizeDelta = new Vector2(designWidth, 86);
     var target = root.GetComponent<Image>();
     target.color = Color.clear;
     var button = root.GetComponent<Button>();
     button.targetGraphic = target;
     button.onClick.AddListener(action);

     AddIconVisuals(rect, GameResources.Load<Texture2D>("Mobile/UI/MenuIcons/Icon-" + key),
         GameResources.Load<Texture2D>("Mobile/UI/MenuIcons/Label-" + key), caption);
     root.AddComponent<MobileUIFeedback>();
     return rect;
 }

 private void AddIconVisuals(RectTransform rect, Texture2D texture, Texture2D captionArt, string caption)
 {
     rect.sizeDelta = new Vector2(designWidth, 86);
     var art = new GameObject("Artwork", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
     art.transform.SetParent(rect, false);
     art.rectTransform.anchorMin = art.rectTransform.anchorMax = new Vector2(.5f, 1);
     art.rectTransform.pivot = new Vector2(.5f, 1);
     art.rectTransform.anchoredPosition = Vector2.zero;
     art.rectTransform.sizeDelta = Vector2.one * 66;
     art.texture = texture;
     art.raycastTarget = false;
     art.enabled = texture != null;

     if (captionArt)
     {
         var captionImage = new GameObject("Label", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
         var labelRect = captionImage.rectTransform;
         labelRect.SetParent(rect, false);
         labelRect.anchorMin = labelRect.anchorMax = new Vector2(.5f, 0);
         float aspect = (float)captionArt.width / captionArt.height;
         float height = Mathf.Min(19f, 84f / aspect);
         labelRect.sizeDelta = new Vector2(height * aspect, height);
         labelRect.anchoredPosition = new Vector2(0,9);
         captionImage.texture = captionArt;
         captionImage.raycastTarget = false;
         return;
     }

     var label = new GameObject("Label", typeof(RectTransform), typeof(MobileSharpText)).GetComponent<MobileSharpText>();
     label.transform.SetParent(rect, false);
     label.rectTransform.anchorMin = Vector2.zero;
     label.rectTransform.anchorMax = Vector2.right;
     label.rectTransform.offsetMin = new Vector2(-8, 0);
     label.rectTransform.offsetMax = new Vector2(8, 21);
     label.font = GameResources.Load<Font>("Shared/Cultivation/Fonts/CombatPower-SerifBold");
     if (!label.font) label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
     label.fontSize = 15;
     label.horizontalOverflow = HorizontalWrapMode.Overflow;
     label.alignment = TextAnchor.MiddleCenter;
     label.color = new Color(1f, .864f, .562f, 1f);
     label.text = caption;
     label.raycastTarget = false;
     var outline = label.gameObject.AddComponent<Outline>();
     outline.effectColor = new Color(.035f, .022f, .008f, 1f);
     outline.effectDistance = new Vector2(1f, -1f);
 }
 void OpenExpedition() => MobileExpeditionMapPicker.Show(GetComponentInParent<Canvas>().rootCanvas.transform);
 internal float EventColumnX, EventToggleSize;
 internal float EventTopInset { get; set; }
 public float designWidth=72,gap=8,rightPadding=8;
 void OnEnable(){Place();}
 void LateUpdate()
 {
     Place();
     if (Application.isPlaying) AnimateShortcuts();
 }
 internal static bool UseDesktopLayout => Application.platform == RuntimePlatform.WindowsPlayer
     || Application.platform == RuntimePlatform.OSXPlayer || Application.platform == RuntimePlatform.LinuxPlayer
     || (Application.isEditor && Screen.width >= Screen.height);
 internal static float DesktopHudScale(RectTransform area) =>
     Mathf.Clamp(Mathf.Min(area.rect.width / 1100f, area.rect.height / 1050f), .35f, 1f);
 private Vector2 originalToggleSize;
 private RectTransform desktopCharacter, desktopQuest, desktopMail, desktopSettings, desktopDock;
 void Place(){var root=transform as RectTransform;var parent=root?root.parent as RectTransform:null;if(!parent||!shop||!mentorship)return;
 if (ToggleRect && EventTopInset <= 0 && originalToggleSize != Vector2.zero && ToggleRect.sizeDelta != originalToggleSize)
     ToggleRect.sizeDelta = originalToggleSize;
 if (Application.isPlaying && UseDesktopLayout)
 {
     PlaceDesktop(root, parent);
     return;
 }
 float scale = Mathf.Max(.1f, (parent.rect.width - 24) / 430f);
 float stack = PlaceMobileIcon(mentorship, 0);
 stack = PlaceMobileIcon(shop, stack);
 stack = PlaceMobileIcon(expedition, stack);
 stack = PlaceMobileIcon(rankings, stack);
 stack = PlaceMobileIcon(arena, stack);
 float itemsHeight = stack;
 stack = PlaceToggle(stack, false);
 float bottom = arena ? 155 * scale : 210 + (84 + gap) * scale;
 scale = Mathf.Max(.1f, Mathf.Min(scale, (parent.rect.height - bottom - Mathf.Max(128 * scale, EventTopInset)) / Mathf.Max(stack, 1)));
 root.anchorMin = root.anchorMax = root.pivot = new Vector2(1, 0);
 root.localScale = Vector3.one * scale;
 root.anchoredPosition = new Vector2(-rightPadding * scale, bottom);
 if (EventTopInset > 0 && ToggleRect)
 {
     scale = Mathf.Max(.1f, Mathf.Min(Mathf.Max(.1f, (parent.rect.width - 24) / 430f),
         (parent.rect.height - bottom - EventTopInset - EventToggleSize) / Mathf.Max(1, itemsHeight)));
     ToggleRect.sizeDelta = Vector2.one * (EventToggleSize / scale);
     stack = PlaceToggle(itemsHeight, false);
     root.localScale = Vector3.one * scale;
     root.anchoredPosition = new Vector2(EventColumnX + designWidth * .5f * scale,
         parent.rect.height - EventTopInset - (stack - gap) * scale);
 }
 root.sizeDelta = new Vector2(designWidth, stack);
 }
 private void PlaceDesktop(RectTransform root, RectTransform area)
 {
     float scale = DesktopHudScale(area);
     if (!desktopCharacter)
     {
         foreach (var rect in gameObject.scene.GetRootGameObjects())
         {
             var hud = rect.transform.Find("Safe Area/Character HUD") as RectTransform;
             if (!hud) continue;
             desktopCharacter = hud;
             break;
         }
     }
     if (!desktopQuest) desktopQuest = area.Find("Quest HUD") as RectTransform;
     if (!desktopMail) desktopMail = area.Find("Mail Button") as RectTransform;
     if (!desktopSettings) desktopSettings = area.Find("Settings Button") as RectTransform;
     if (!desktopDock) desktopDock = area.Find("Taskbar") as RectTransform;
     if (desktopCharacter) Pin(desktopCharacter, new Vector2(0, 1), new Vector2(24, -20) * scale, .43f * scale);
     if (desktopQuest) Pin(desktopQuest, new Vector2(0, 1), new Vector2(24, -179) * scale, .79f * scale);
     if (desktopMail) Pin(desktopMail, new Vector2(1, 1), new Vector2(-146, -20) * scale, .48f * scale);
     if (desktopSettings) Pin(desktopSettings, new Vector2(1, 1), new Vector2(-24, -20) * scale, .48f * scale);
     if (desktopDock)
     {
         desktopDock.anchorMin = desktopDock.anchorMax = new Vector2(.5f, 0);
         desktopDock.anchoredPosition = Vector2.up * (16 * scale);
         desktopDock.sizeDelta = new Vector2(Mathf.Min((area.rect.width - 24) / scale, 730), 125);
         desktopDock.localScale = new Vector3(scale, scale, 1);
     }
     Pin(root, Vector2.one, new Vector2(-24 * scale, -Mathf.Max(160 * scale, EventTopInset)), (arena ? 1f : 1.18f) * scale);
     if (EventTopInset > 0 && ToggleRect)
     {
         ToggleRect.sizeDelta = Vector2.one * (EventToggleSize / root.localScale.x);
         root.anchoredPosition = new Vector2(EventColumnX + designWidth * .5f * root.localScale.x, -EventTopInset);
     }
     float top = PlaceToggle(0, true);
     top = PlaceDesktopIcon(arena, top);
     top = PlaceDesktopIcon(rankings, top);
     top = PlaceDesktopIcon(expedition, top);
     top = PlaceDesktopIcon(shop, top);
     PlaceDesktopIcon(mentorship, top);
 }
 private float PlaceMobileIcon(RectTransform icon, float bottom)
 {
     if (!icon) return bottom;
     Anchor(icon);
     icon.anchoredPosition = Vector2.up * bottom;
     return bottom + icon.rect.height + gap;
 }
 private float PlaceDesktopIcon(RectTransform icon, float top)
 {
     if (!icon) return top;
     icon.anchorMin = icon.anchorMax = icon.pivot = Vector2.one;
     icon.anchoredPosition = Vector2.down * top;
     return top + icon.rect.height + gap;
 }
 private float PlaceToggle(float edge, bool desktop)
 {
     var toggle = ToggleRect;
     if (!toggle) return edge;
     toggle.anchorMin = toggle.anchorMax = desktop ? Vector2.one : Vector2.right;
     toggle.pivot = new Vector2(.5f, .5f);
     float center = edge + toggle.rect.height * .5f;
     toggle.anchoredPosition = new Vector2(-designWidth * .5f, desktop ? -center : center);
     return edge + toggle.rect.height + gap;
 }
 private static void Pin(RectTransform rect, Vector2 anchor, Vector2 offset, float scale)
 {
     rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
     rect.anchoredPosition = offset;
     rect.localScale = new Vector3(scale, scale, 1);
 }
 static void Anchor(RectTransform icon){icon.anchorMin=icon.anchorMax=new Vector2(1,0);icon.pivot=new Vector2(1,0);if(!Application.isPlaying||!icon.GetComponent<MobileUIFeedback>())icon.localScale=Vector3.one;}
}
