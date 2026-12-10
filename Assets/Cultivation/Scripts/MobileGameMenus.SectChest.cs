using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class MobileGameMenus
{
    private const string SectChestRoute = "mobile/sect-chest";
    private const string SectChestPath = "Sections/Chest/";

    [Serializable]
    private sealed class SectChestState
    {
        public bool active, opened, rewarded;
        public string round;
        public SectChestClue[] clues;
        public long balance;
    }

    [Serializable]
    private sealed class SectChestClue
    {
        public int position;
        public string digit;
    }

    [Serializable]
    private sealed class SectChestGuess
    {
        public string code, round;
    }

    private readonly InputField[] sectChestDigits = new InputField[5];
    private Button sectChestOpen;
    private Text sectChestStatus;
    private SectChestState sectChestState;
    private string sectChestMessage;
    private bool sectChestBusy;
    private float sectChestLoadedAt = float.NegativeInfinity;

    private void BindSectChest()
    {
        for (int i = 0; i < sectChestDigits.Length; i++)
        {
            var field = SectControl<InputField>(SectChestPath + "Digit " + (i + 1));
            sectChestDigits[i] = field;
            field.onValidateInput = (_, __, character) =>
                character is >= '0' and <= '9' ? character : '\0';
            field.onValueChanged.RemoveAllListeners();
            field.onValueChanged.AddListener(_ => RenderSectChest());
        }
        sectChestOpen = SectControl<Button>(SectChestPath + "Open");
        sectChestStatus = SectControl<Text>(SectChestPath + "Status");
        sectChestOpen.onClick.RemoveAllListeners();
        sectChestOpen.onClick.AddListener(() =>
        {
            if (!CanOpenSectChest()) return;
            StartCoroutine(RequestSectChest(ReadSectChestCode(), sectDataRevision));
        });
    }

    private void ClearSectChest()
    {
        sectChestState = null;
        sectChestMessage = null;
        sectChestBusy = false;
        sectChestLoadedAt = float.NegativeInfinity;
        ClearSectChestDigits();
    }

    private void ClearSectChestDigits()
    {
        foreach (var field in sectChestDigits)
            if (field) field.SetTextWithoutNotify("");
    }

    private string ReadSectChestCode()
    {
        var code = new char[sectChestDigits.Length];
        for (int i = 0; i < code.Length; i++)
        {
            string digit = sectChestDigits[i].text;
            if (digit.Length != 1 || digit[0] is < '0' or > '9') return null;
            code[i] = digit[0];
        }
        return new string(code);
    }

    private void DrawSectChest(bool knownSect)
    {
        if (!sectChestBusy && knownSect && Time.unscaledTime - sectChestLoadedAt > 30f)
            StartCoroutine(RequestSectChest(null, sectDataRevision));
        RenderSectChest();
    }

    private bool CanOpenSectChest() =>
        !sectChestBusy && sectChestState?.active == true && !sectChestState.opened &&
        ReadSectChestCode() != null;

    private void RenderSectChest()
    {
        bool canEdit = !sectChestBusy && sectChestState?.active == true && !sectChestState.opened;
        for (int i = 0; i < sectChestDigits.Length; i++)
        {
            int position = i + 1;
            var clues = sectChestState?.clues;
            var known = clues == null ? null : Array.Find(clues, clue => clue?.position == position);
            var field = sectChestDigits[i];
            if (known != null) field.SetTextWithoutNotify(known.digit);
            field.interactable = canEdit && known == null;
            field.textComponent.color = known != null ? new Color(1f, .81f, .39f) : Color.white;
            if (field.targetGraphic)
                field.targetGraphic.color = known != null ? new Color(.23f, .26f, .17f) : new Color(.06f, .13f, .18f);
        }
        sectChestOpen.interactable = CanOpenSectChest();
        sectChestStatus.text = sectChestMessage ??
            (sectChestState?.opened == true ? "Bạn đã nhận thưởng lượt này." :
                sectChestState?.active == true ? "Điền các ô còn trống để mở rương." :
                "Chưa có mã đang hoạt động.");
    }

    private IEnumerator RequestSectChest(string code, int revision)
    {
        bool opening = code != null;
        sectChestBusy = true;
        sectChestMessage = opening ? "Đang kiểm tra mật mã…" : "Đang tải manh mối…";
        RenderSectChest();

        var reply = new ApiReply();
        yield return Request(
            SectChestRoute,
            opening ? JsonUtility.ToJson(new SectChestGuess { code = code, round = sectChestState.round }) : null,
            json =>
            {
                if (revision != sectDataRevision) return;
                var result = JsonUtility.FromJson<SectChestState>(json);
                if (result == null) throw new ArgumentException("Missing sect chest state.");
                if (sectChestState?.round != result.round) ClearSectChestDigits();
                sectChestState = result;
                sectChestMessage = result.rewarded ? "Đã mở rương và nhận thưởng." : null;
                if (result.opened) ClearSectChestDigits();
            },
            reply,
            note =>
            {
                if (revision == sectDataRevision) sectChestMessage = note;
            });

        if (revision != sectDataRevision) yield break;
        sectChestBusy = false;
        sectChestLoadedAt = Time.unscaledTime;
        if (opening && reply.status == 412)
        {
            ClearSectChestDigits();
            yield return RequestSectChest(null, revision);
            yield break;
        }
        RenderSectChest();
        if (reply.ok && opening && sectChestState?.opened == true)
        {
            walletBalance = sectChestState.balance;
            if (shopState != null) shopState.balance = sectChestState.balance;
            yield return WaitForRefresh();
            yield return Refresh();
        }
    }
}
