using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using LostPassenger.Core;

namespace LostPassenger.FP
{
    /// <summary>
    /// Resident Evil-style Trip Diary / Journal ([J] hotkey) + One-at-a-Time Active Task Guide!
    /// Automatically logs every Vault Code Note, Ancient Sphinx Tablet, and Story Diary page
    /// you read, displays your live decoded code/runes, and points you directly to the ONE next
    /// objective with exact street hint and live meter distance so you never get lost.
    /// </summary>
    public class CairoJournal : MonoBehaviour
    {
        public static CairoJournal Instance { get; private set; }

        public struct Entry
        {
            public string key;
            public string title;
            public string body;
            public string tag;
        }

        [Header("Journal Overlay UI")]
        public GameObject journalModal;
        public TextMeshProUGUI activeStepText;
        public TextMeshProUGUI codesText;
        public TextMeshProUGUI entryCountText;
        public TextMeshProUGUI entryHeaderText;
        public TextMeshProUGUI entryBodyText;
        public Button prevEntryBtn;
        public Button nextEntryBtn;
        public Button closeBtn;

        public bool IsOpen { get; private set; }
        public int CollectedCount => entries.Count;
        public int TotalNotesInWorld { get; private set; }

        private readonly List<Entry> entries = new();
        private readonly HashSet<string> collectedKeys = new();
        private readonly string[] knownDigits = { "_", "_", "_", "_" };
        private readonly string[] knownRunes = { "?", "?", "?" };
        private int selectedIndex;
        private InputAction jKey;

        private void Awake()
        {
            Instance = this;
            jKey = new InputAction("ToggleJournal", InputActionType.Button, "<Keyboard>/j");
        }

        private void Start()
        {
            TotalNotesInWorld = Mathf.Max(1, FindObjectsByType<GizaClueNote>().Length);
            if (prevEntryBtn != null) prevEntryBtn.onClick.AddListener(() => { if (entries.Count > 0) { selectedIndex = (selectedIndex - 1 + entries.Count) % entries.Count; RefreshModal(); } });
            if (nextEntryBtn != null) nextEntryBtn.onClick.AddListener(() => { if (entries.Count > 0) { selectedIndex = (selectedIndex + 1) % entries.Count; RefreshModal(); } });
            if (closeBtn != null) closeBtn.onClick.AddListener(() => SetOpen(false));
            if (journalModal != null) journalModal.SetActive(false);
        }

        private void OnEnable() => jKey?.Enable();
        private void OnDisable() => jKey?.Disable();
        private void OnDestroy() { jKey?.Dispose(); if (Instance == this) Instance = null; }

        public bool HasReadNote(string noteName) => collectedKeys.Contains(noteName);

        public void RecordNote(GizaClueNote note, string resolvedBody)
        {
            if (note == null) return;
            var dir = CairoDirector.Instance;
            if (dir != null)
            {
                if (note.noteKind == GizaNoteKind.VaultDigit && note.index >= 0 && note.index < 4)
                    knownDigits[note.index] = dir.VaultCode[note.index].ToString();
                else if (note.noteKind == GizaNoteKind.SphinxOrder && note.index >= 0 && note.index < 3)
                    knownRunes[note.index] = dir.SphinxOrder[note.index];
            }

            if (collectedKeys.Add(note.name))
            {
                string tag = note.noteKind == GizaNoteKind.VaultDigit ? "VAULT CLUE" :
                             (note.noteKind == GizaNoteKind.SphinxOrder ? "SPHINX RUNE" : "DIARY PAGE");
                entries.Add(new Entry { key = note.name, title = note.title, body = resolvedBody, tag = tag });
                selectedIndex = entries.Count - 1;
                FriendsPatienceHUD.Instance?.AddPatience(3f, "Saved to Journal [J]");
                dir?.ShowBanner($"LOGGED TO JOURNAL [J] ({entries.Count}/{TotalNotesInWorld})", Palette.PropTealLight);
            }
            if (IsOpen) RefreshModal();
        }

        public void RecordMilestone(string key, string title, string body, string tag = "TRIP LOG")
        {
            if (string.IsNullOrEmpty(key) || !collectedKeys.Add(key)) return;
            entries.Add(new Entry { key = key, title = title, body = body, tag = tag });
            selectedIndex = entries.Count - 1;
            if (IsOpen) RefreshModal();
        }

        public int VaultDigitsFoundCount()
        {
            int c = 0;
            foreach (var d in knownDigits) if (d != "_") c++;
            return c;
        }

        public int RunesFoundCount()
        {
            int c = 0;
            foreach (var r in knownRunes) if (r != "?") c++;
            return c;
        }

        public string VaultProgressString() => string.Join(" ", knownDigits);
        public string SphinxProgressString() => string.Join(" - ", knownRunes);

        /// <summary>
        /// Computes the SINGLE next Resident Evil-style objective, concise location hint, and live distance!
        /// </summary>
        public string BuildActiveTaskSummary(CairoDirector dir)
        {
            if (dir == null || dir.player == null) return "";
            Vector3 pp = dir.player.transform.position;

            string DistTo(string objName)
            {
                var go = GameObject.Find(objName);
                if (go == null) return "";
                int m = Mathf.RoundToInt(Vector3.Distance(pp, go.transform.position));
                return $" ({m}m)";
            }

            string NearestUnread(GizaNoteKind kind, out string foundLabel)
            {
                GizaClueNote best = null;
                float bestD = float.MaxValue;
                foreach (var n in FindObjectsByType<GizaClueNote>())
                {
                    if (n.noteKind != kind || collectedKeys.Contains(n.name)) continue;
                    float d = Vector3.Distance(pp, n.transform.position);
                    if (d < bestD) { bestD = d; best = n; }
                }
                if (best != null)
                {
                    foundLabel = best.title;
                    return $" ({Mathf.RoundToInt(bestD)}m)";
                }
                foundLabel = "";
                return "";
            }

            int bags = dir.BagsReturned;
            if (bags < 2)
            {
                var held = GrabbableLoot.CurrentlyHeld;
                if (held != null && held.isFriendBag)
                {
                    return $"<b>STEP 1/7 • RETURN CREW BAGS ({bags}/2)</b>\n" +
                           $"Carrying: {held.lootLabel}\n" +
                           $"Drop on Room 304 Pad{DistTo("HotelBagDropPad")} & press [E]!";
                }

                GrabbableLoot nearestBag = null;
                float bestBagDist = float.MaxValue;
                foreach (var l in FindObjectsByType<GrabbableLoot>())
                {
                    if (l == null || l.Delivered || !l.isFriendBag) continue;
                    float d = Vector3.Distance(pp, l.transform.position);
                    if (d < bestBagDist) { bestBagDist = d; nearestBag = l; }
                }
                string bagHint = nearestBag != null
                    ? $"{nearestBag.lootLabel} ({Mathf.RoundToInt(bestBagDist)}m) → [G] to Room 304"
                    : "Bring Peter & Casper's bags to Room 304 [E]";
                return $"<b>STEP 1/7 • RETURN CREW BAGS ({bags}/2)</b>\n" +
                       $"Next: {bagHint}\n" +
                       $"Vault: {VaultDigitsFoundCount()}/4  •  [J] JOURNAL ({CollectedCount}/{TotalNotesInWorld})";
            }

            if (!dir.HasEgpPack)
            {
                int vc = VaultDigitsFoundCount();
                if (vc < 4)
                {
                    string dist = NearestUnread(GizaNoteKind.VaultDigit, out string lbl);
                    return $"<b>STEP 2/7 • FIND VAULT NOTES ({vc}/4)</b>\n" +
                           $"Next: {lbl}{dist}\n" +
                           $"Code so far: {VaultProgressString()}   •   [J] JOURNAL ({CollectedCount}/{TotalNotesInWorld})";
                }
                return $"<b>STEP 3/7 • CRACK EXCHANGE VAULT</b>\n" +
                       $"Go to NE District Vault{DistTo("ExchangeVault")}\n" +
                       $"Enter Code: <color=#F5C438>{dir.VaultCode}</color>   •   [J] JOURNAL ({CollectedCount}/{TotalNotesInWorld})";
            }

            if (!dir.HasSphinxMedallion)
            {
                int rc = RunesFoundCount();
                if (rc < 3)
                {
                    string dist = NearestUnread(GizaNoteKind.SphinxOrder, out string lbl);
                    return $"<b>STEP 4/7 • FIND SPHINX TABLETS ({rc}/3)</b>\n" +
                           $"Next: {lbl}{dist}\n" +
                           $"Runes: {SphinxProgressString()}   •   [J] JOURNAL ({CollectedCount}/{TotalNotesInWorld})";
                }
                return $"<b>STEP 5/7 • ACTIVATE SPHINX RUNES</b>\n" +
                       $"North Plateau Pedestal{DistTo("SphinxPedestal")}\n" +
                       $"Order: <color=#F5C438>{SphinxProgressString()}</color>   •   [J] JOURNAL ({CollectedCount}/{TotalNotesInWorld})";
            }

            if (dir.StopsDone < dir.totalStops)
            {
                string nextStop = !dir.CigDone ? "Supa's Cig Shop" :
                                  (!dir.PerfumeDone ? "Perfume Shop" :
                                  (!dir.DinnerDone ? "Fancy Restaurant" : "Ice Cream Parlor"));
                string stopObj = !dir.CigDone ? "CigShop" :
                                 (!dir.PerfumeDone ? "PerfumeShop" :
                                 (!dir.DinnerDone ? "FancyRestaurant" : "IceCreamParlor"));
                return $"<b>STEP 6/7 • BAZAAR STOPS ({dir.StopsDone}/{dir.totalStops})</b>\n" +
                       $"Next: {nextStop}{DistTo(stopObj)}\n" +
                       $"Press [E] inside store   •   [J] JOURNAL ({CollectedCount}/{TotalNotesInWorld})";
            }

            string zillaHint = dir.HasTwoZillaCoin ? "2 Zilla Coin + EGP + Stories!" : "Offer 2 Zilla + EGP + Medallion!";
            return $"<b>STEP 7/7 • RECOVER THE PASSPORT!</b>\n" +
                   $"Keffiyeh Seller at Great Pyramid{DistTo("KeffiyehSellerBoss")}\n" +
                   $"{zillaHint}   •   [J] JOURNAL ({CollectedCount}/{TotalNotesInWorld})";
        }

        public void ForceClose()
        {
            IsOpen = false;
            if (journalModal != null) journalModal.SetActive(false);
        }

        public void SetOpen(bool open)
        {
            var dir = CairoDirector.Instance;
            if (open && dir != null && (!dir.IsRunning || dir.IsModalOpen)) return;
            IsOpen = open;
            if (journalModal != null) journalModal.SetActive(open);
            if (dir != null)
            {
                dir.SetJournalOpenState(open);
                if (dir.player != null)
                {
                    dir.player.ControlsActive = !open && dir.IsRunning && !dir.IsModalOpen;
                    dir.player.SetCursorLocked(!open && dir.IsRunning && !dir.IsModalOpen);
                }
            }
            if (open) RefreshModal();
        }

        public void RefreshModal()
        {
            var dir = CairoDirector.Instance;
            if (activeStepText != null) activeStepText.text = BuildActiveTaskSummary(dir);
            if (codesText != null)
            {
                int bags = dir != null ? dir.BagsReturned : 0;
                string zilla = (dir != null && dir.HasTwoZillaCoin) ? "<color=#4EC4B4>FOUND</color>" : "<color=#B9C6D3>MISSING</color>";
                string egpState = (dir != null && dir.HasEgpPack) ? "UNLOCKED!" : $"{VaultDigitsFoundCount()}/4";
                string sphState = (dir != null && dir.HasSphinxMedallion) ? "EARNED!" : $"{RunesFoundCount()}/3";
                int stops = dir != null ? dir.StopsDone : 0;
                int totalStops = dir != null ? dir.totalStops : 4;
                codesText.text =
                    $"CREW BAGS (ROOM 304):  <color=#F5C438>{bags}/2</color>   •   2 ZILLA COIN: {zilla}   •   STOPS: {stops}/{totalStops}\n" +
                    $"EXCHANGE VAULT CODE:  <color=#F5C438>{VaultProgressString()}</color> ({egpState})   •   SPHINX: <color=#4CC9FF>{SphinxProgressString()}</color> ({sphState})";
            }
            if (entryCountText != null) entryCountText.text = $"LOGGED ENTRIES: {entries.Count}   (NOTES: {TotalNotesInWorld} IN WORLD)";

            if (entries.Count == 0)
            {
                if (entryHeaderText != null) entryHeaderText.text = "NO NOTES COLLECTED YET";
                if (entryBodyText != null) entryBodyText.text = "Walk around Star View Inn, stores, Camel Stables & Taxi Depot.\nPress [E] on glowing scrolls and stone tablets to file them here!";
            }
            else
            {
                selectedIndex = Mathf.Clamp(selectedIndex, 0, entries.Count - 1);
                var e = entries[selectedIndex];
                if (entryHeaderText != null) entryHeaderText.text = $"[{e.tag}]  {e.title}   ({selectedIndex + 1}/{entries.Count})";
                if (entryBodyText != null) entryBodyText.text = e.body;
            }
        }

        private void Update()
        {
            if (PauseMenuController.IsPaused) return;
            var dir = CairoDirector.Instance;
            if (dir == null || !dir.IsRunning) return;
            if (jKey.WasPressedThisFrame())
            {
                if (IsOpen) SetOpen(false);
                else if (!dir.IsModalOpen) SetOpen(true);
            }
        }
    }
}
