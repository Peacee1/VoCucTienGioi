using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

using UnityEngine.UI;

public sealed partial class MobileGameMenus
{
    [Serializable]
    private sealed class SectRoster
    {
        public SectMember[] entries;
        public int total;
    }

    [Serializable]
    private sealed class SectMember
    {
        public string account, name, sect, role;
        public double value;
        public int rank, appearance;
    }

    private const int SectRosterRows = 7;
    private static readonly string[] SectSections = { "Roster", "Contribution", "Alchemy", "Garden", "Boss", "Chest" };
    private readonly Button[] sectTabs = new Button[SectSections.Length];
    private readonly Transform[] sectSections = new Transform[SectSections.Length];
    private readonly Dictionary<string, (Texture2D texture, Material material)> sectPortraits =
        new Dictionary<string, (Texture2D texture, Material material)>();
    private RectTransform sectLayout;
    private string displayedSectBanner;
    private SectRoster sectRoster;
    private string sectDataKey, sectRosterError;
    private int sectSection, sectRosterPage, sectDataRevision;
    private bool sectRosterLoading;
    private float sectRosterFetchedAt;

    private T SectControl<T>(string path) where T : Component
    {
        var target = sectLayout.Find(path);
        return target.GetComponent<T>();
    }

    private void BindSectScreen(RectTransform page)
    {
        sectLayout = (RectTransform)page.Find("Layout");
        for (int i = 0; i < SectSections.Length; i++)
        {
            int section = i;
            var button = SectControl<Button>("Tabs/Tab " + i);
            sectTabs[i] = button;
            sectSections[i] = sectLayout.Find("Sections/" + SectSections[i]);
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() =>
            {
                sectSection = section;
                if (section == 0) sectRosterError = null;
                if (section == 1) contributionReadAt = float.NegativeInfinity;
                if (section == 5) sectChestLoadedAt = float.NegativeInfinity;
                DrawSectScreen();
            });
        }
        BindSectPageButton("Previous", -1);
        BindSectPageButton("Next", 1);
        BindSectTransfer();
        BindGarden();
        BindSectChest();
        BindContribution();
    }

    private void BindSectTransfer()
    {
        var roster = (RectTransform)sectSections[0];
        if (roster.Find("Đổi tông môn")) return;
        var button = MobileExpeditionMapPicker.AddButton(roster, "Đổi tông môn", Vector2.zero,
            new Vector2(128, 32), ShowSectTransfer);
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
        rect.anchoredPosition = new Vector2(-14, -8);
    }

    [Serializable]
    private sealed class SectTransferRequest { public string sect, itemId; }

    private void ShowSectTransfer()
    {
        string source = profile?.sect ?? MobileServantArea.CurrentProfile?.sect;
        int count = bag?.items?.sectTransfer ?? 0;
        string cardId = bag?.itemHeads?.sectTransfer;
        var card = new Entry { key = "sectTransfer", name = "Thẻ Chuyển Tông Môn", amount = count };
        bool ready = source is "linhkhe" or "huyetkhe" or "dankhe";
        ready &= bag?.items != null && (count == 0 || !string.IsNullOrEmpty(cardId));
        card.description = !ready ? "Đang tải thông tin nhân vật và túi đồ."
            : $"Mỗi lần chuyển cần 1 thẻ. Bạn đang có {count} thẻ.";
        var actions = new List<(string, Action, bool)>();
        foreach (string target in new[] { "linhkhe", "huyetkhe", "dankhe" })
        {
            if (!ready || target == source) continue;
            actions.Add((SectName(target), () =>
            {
                card.description = $"Dùng 1 thẻ để gia nhập {SectName(target)}? Chức vụ ở tông mới sẽ là đệ tử.";
                ItemInformation(sectLayout, card, ("Xác nhận", () =>
                {
                    if (!busy) StartCoroutine(Mutate("mobile/sect-transfer-card",
                        JsonUtility.ToJson(new SectTransferRequest { sect = target, itemId = cardId })));
                }, !busy), ("Quay lại", ShowSectTransfer, true));
            }, count > 0 && !busy));
        }
        actions.Add(("Đóng", null, true));
        ItemInformation(sectLayout, card, actions.ToArray());
    }

    private void BindGarden()
    {
        var garden = (RectTransform)sectSections[3];
        var status = SectControl<Text>("Sections/Garden/Status");
        status.gameObject.SetActive(false);
        SectControl<Text>("Sections/Garden/Description").text = "Chạm vào linh thực trong vườn để xem hạt giống.";
        if (garden.Find("Xem vườn")) return;
        var button = MobileExpeditionMapPicker.AddButton(garden, "Xem vườn", Vector2.zero,
            new Vector2(172, 44), EnterSectGarden);
        var rect = (RectTransform)button.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0f);
        rect.pivot = new Vector2(.5f, 0f);
        rect.anchoredPosition = new Vector2(0f, 30f);
    }

    private void EnterSectGarden()
    {
        if (!Application.CanStreamedLevelBeLoaded(MobileHerbGarden.ScenePath)) return;
        var button = SectControl<Button>("Sections/Garden/Xem vườn");
        if (!button.interactable) return;
        button.interactable = false;
        UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(MobileHerbGarden.ScenePath);
    }

    private void RestoreSectGarden()
    {
        if (!MobileHerbGarden.ReturnToSectGarden) return;
        MobileHerbGarden.ReturnToSectGarden = false;
        Open("Tông Môn");
        sectSection = 3;
        DrawSectScreen();
    }

    private void BindSectPageButton(string name, int direction)
    {
        var button = SectControl<Button>("Sections/Roster/" + name);
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() =>
        {
            sectRosterPage += direction;
            RenderSectRoster();
        });
    }

    private void ResetSectScreen()
    {
        sectSection = 0;
        sectRosterPage = 0;
        sectRosterError = null;
    }

    private void DrawSectScreen()
    {
        if (!sectLayout) return;
        string sect = profile?.sect ?? MobileServantArea.CurrentProfile?.sect;
        bool knownSect = sect is "linhkhe" or "huyetkhe" or "dankhe";
        string dataKey = knownSect ? sect + ":" + MobileEntry.SessionCookie : null;
        if (sectDataKey != dataKey)
        {
            sectDataKey = dataKey;
            sectDataRevision++;
            sectRoster = null;
            sectRosterPage = 0;
            sectRosterError = null;
            sectRosterLoading = false;
            ClearSectChest();
            ClearContribution();
        }

        Color accent = sect switch
        {
            "linhkhe" => new Color(.51f, .79f, .98f),
            "huyetkhe" => new Color(1f, .64f, .56f),
            "dankhe" => new Color(.53f, .92f, .74f),
            _ => new Color(.95f, .8f, .49f)
        };
        var name = SectControl<Text>("Sect Name");
        string banner = sect switch
        {
            "linhkhe" => "LinhKhe",
            "huyetkhe" => "HuyetKhe",
            _ => "DanKhe"
        };
        if (displayedSectBanner != banner)
        {
            var texture = GameResources.Load<Texture2D>("Mobile/UI/Sect/Sect-Banner-" + banner);
            if (texture)
            {
                SectControl<RawImage>("Sect Crest Backdrop").texture = texture;
                displayedSectBanner = banner;
            }
        }
        name.text = knownSect ? SectName(sect) : "Tông Môn";
        name.color = accent;
        SectControl<Text>("Sect Role").text = knownSect
            ? (State?.Title ?? "Đang tải chức vụ…")
            : "Đang tải thông tin tông môn…";

        for (int i = 0; i < sectTabs.Length; i++)
        {
            bool selected = i == sectSection;
            var button = sectTabs[i];
            button.targetGraphic.color = selected
                ? Color.Lerp(new Color(.065f, .16f, .19f), accent, .22f)
                : new Color(.065f, .16f, .19f);
            button.transform.Find("Label").GetComponent<Text>().color =
                selected ? accent : new Color(.97f, .88f, .70f);
            button.transform.Find("Selected").gameObject.SetActive(selected);
            sectSections[i].gameObject.SetActive(selected);
        }

        if (sectSection != 0)
        {
            if (sectSection == 1) DrawContribution(knownSect);
            if (sectSection == 5) DrawSectChest(knownSect);
            return;
        }

        if (knownSect && !sectRosterLoading && sectRosterError == null &&
            (sectRoster == null || Time.unscaledTime - sectRosterFetchedAt > 30f))
        {
            sectRosterLoading = true;
            StartCoroutine(FetchSectRoster(sect, sectDataRevision));
        }
        RenderSectRoster();
    }

    private IEnumerator FetchSectRoster(string sect, int revision)
    {
        var reply = new ApiReply();
        yield return Request("mobile/sect-roster", null, json =>
        {
            if (revision != sectDataRevision) return;
            var result = JsonUtility.FromJson<SectRoster>(json);
            if (result?.entries == null) throw new ArgumentException("Missing sect roster.");
            result.entries = Array.FindAll(result.entries, entry => entry != null && entry.sect == sect);
            sectRoster = result;
            sectRosterFetchedAt = Time.unscaledTime;
        }, reply, _ => { });

        if (revision != sectDataRevision) yield break;
        sectRosterLoading = false;
        sectRosterError = reply.ok ? null : "Chưa tải được danh sách. Bấm lại tab Tu sĩ để thử lại.";
        if (SectRosterVisible()) RenderSectRoster();
    }

    private bool SectRosterVisible() =>
        current == "Tông Môn" && sectSection == 0 && panel && MobileUIPanelMotion.IsVisible(panel.gameObject);

    private void RenderSectRoster()
    {
        const string roster = "Sections/Roster/";
        int count = sectRoster?.entries.Length ?? 0;
        int pages = Mathf.Max(1, (count + SectRosterRows - 1) / SectRosterRows);
        sectRosterPage = Mathf.Clamp(sectRosterPage, 0, pages - 1);
        int offset = sectRosterPage * SectRosterRows;
        for (int i = 0; i < SectRosterRows; i++)
        {
            string path = roster + "Row " + i;
            var row = sectLayout.Find(path);
            int index = offset + i;
            row.gameObject.SetActive(index < count);
            if (index >= count) continue;
            var member = sectRoster.entries[index];
            SectControl<Text>(path + "/Rank").text = member.rank > 0 ? member.rank.ToString() : "—";
            var name = SectControl<Text>(path + "/Name");
            name.supportRichText = false;
            name.text = string.IsNullOrWhiteSpace(member.name) ? "Tu sĩ ẩn danh" : member.name;
            SectControl<Text>(path + "/Detail").text = member.role;
            SectControl<Text>(path + "/Power").text = member.value.ToString("N0", shopCulture);
            var avatar = SectControl<RawImage>(path + "/Avatar");
            var art = MobileChatPreview.GetPortrait(sectPortraits, member.sect, member.appearance >= 2);
            avatar.texture = art.texture;
            avatar.material = art.material;
            avatar.enabled = art.texture && art.material;
        }
        SectControl<Button>(roster + "Previous").interactable = sectRosterPage > 0;
        SectControl<Button>(roster + "Next").interactable = sectRosterPage + 1 < pages;
        SectControl<Text>(roster + "Page").text = count > 0 ? $"{sectRosterPage + 1} / {pages}" : "—";
        SectControl<Text>(roster + "Status").text = sectRosterError ??
            (sectRoster == null
                ? "Đang tải danh sách tu sĩ…"
                : count == 0
                    ? "Chưa có tu sĩ trong danh sách."
                    : $"{count} tu sĩ · Theo chức vụ, rồi lực chiến");
    }

    private void ReleaseSectPortraits()
    {
        foreach (var art in sectPortraits.Values)
            if (art.material) Destroy(art.material);
        sectPortraits.Clear();
    }
}
