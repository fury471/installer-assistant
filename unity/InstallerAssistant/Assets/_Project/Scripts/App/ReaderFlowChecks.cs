#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using InstallerAssistant.AI;
using InstallerAssistant.AR;
using InstallerAssistant.Detection;
using InstallerAssistant.Labels;
using InstallerAssistant.Records;
using InstallerAssistant.UI;
using InstallerAssistant.Verification;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace InstallerAssistant.App.Editor
{
    /// <summary>
    /// Unity Editor batch entry points for UI/QR flow checks and Android builds (see tools/reader-flow-checks/README.md):
    /// Run (Play Mode flow harness), RunImageChecks (direct JPEG/orientation checks), and BuildAndroid.
    /// </summary>
    [InitializeOnLoad]
    public static class ReaderFlowCheckBatch
    {
        const string Pending = "InstallerAssistant.ReaderFlowChecks";
        static ReaderFlowCheckBatch() { EditorApplication.playModeStateChanged += OnPlayMode; }
        public static void Run()
        {
            Application.runInBackground = true;
            SessionState.SetBool(Pending, true);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorApplication.isPlaying = true;
        }
        public static void RunImageChecks()
        {
            new GameObject("Image encoding checks").AddComponent<ReaderFlowChecks>().RunEncodingOnly();
        }
        public static void BuildAndroid()
        {
            const string output = "Builds/InstallerAssistant_ReaderRetry_20261102.apk";
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { "Assets/_Project/Scenes/App.unity" }, locationPathName = output,
                target = BuildTarget.Android, options = BuildOptions.Development });
            Debug.Log("[ReaderFlowChecks] Android build " + report.summary.result + " " + output);
            EditorApplication.Exit(report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
        }
        static void OnPlayMode(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Pending, false)) return;
            SessionState.SetBool(Pending, false);
            new GameObject("Reader flow checks").AddComponent<ReaderFlowChecks>().Begin();
        }
    }

    /// <summary>Exercise the actual reader UI and coroutines with controlled sensor responses. This tests recovery,
    /// not perception accuracy. It builds an unsaved scene and never changes the product or WoZ scenes.</summary>
    public sealed class ReaderFlowChecks : MonoBehaviour
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        InstallerApp app;
        View view;
        Reader reader;
        Operator studyOperator;
        CableLabel label;
        readonly List<string> passed = new List<string>();
        string output;
        bool ready;

        void LateUpdate()
        {
            if (!ready) return;
            Call("UpdateCheck"); Call("LateUpdateCheck");
        }

        public void Begin()
        {
            output = Path.GetFullPath(Path.Combine(Application.dataPath, "../../../data/reader-flow-checks"));
            Directory.CreateDirectory(output);
            StartCoroutine(Guard(Check(), true));
        }
        public void RunEncodingOnly()
        {
            try
            {
                Pump(CheckEncoding(), DateTime.UtcNow.AddSeconds(30));
                Debug.Log("[ReaderFlowChecks] IMAGE CHECKS PASSED: " + passed.Count);
                EditorApplication.Exit(0);
            }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }
        static void Pump(IEnumerator routine, DateTime deadline)
        {
            while (routine.MoveNext())
            {
                if (DateTime.UtcNow > deadline) throw new Exception("Image encoding check timed out");
                if (routine.Current is IEnumerator nested) Pump(nested, deadline);
                else System.Threading.Thread.Sleep(1);
            }
        }
        IEnumerator Guard(IEnumerator routine, bool finish = false)
        {
            while (true)
            {
                object next;
                try { if (!routine.MoveNext()) break; next = routine.Current; }
                catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); yield break; }
                if (next is IEnumerator nested) yield return Guard(nested);
                else yield return next;
            }
            if (finish)
            {
                File.WriteAllText(Path.Combine(output, "checks.txt"), string.Join("\n", passed) + "\nALL PASSED: " + passed.Count);
                Debug.Log("[ReaderFlowChecks] ALL PASSED: " + passed.Count);
                EditorApplication.Exit(0);
            }
        }
        IEnumerator Check()
        {
            UiKit.MakeSprites(); UiKit.LoadFonts(null, null);
            app = new GameObject("InstallerApp under test").AddComponent<InstallerApp>();
            app.enabled = false; // inject services before any production Start / Update can run
            view = new View(); reader = new Reader(); studyOperator = new Operator();
            CableLabel.TryParse("IA|C01|D1|A1610.READER1|A4020E|DEV", out label);
            Set("view", view); Set("wires", reader); Set("secondOpinion", new UnknownOpinion());
            Set("records", new InMemoryRecordStore()); Set("op", studyOperator); Set("style", new OverlayStyle());
            Set("cable", label); Set("rule", AxisCatalog.OsdpReaderOnReader1);
            Set("log", new SessionLog(() => Time.unscaledTime, "reader-flow-check"));
            Set("current", Call("CableFor", label));
            Set("ctrlRecord", new ControllerRecord(label.AtEnd(CableEnd.Controller), AxisCatalog.OsdpReaderOnReader1,
                new[] { 1, 0, 2, 3, -1, -1, -1, -1 }, new[] { .99f,.99f,.99f,.99f,.99f,.99f,.99f,.99f }, new bool[8], DateTime.Now));
            Call("BuildCanvas"); Call("BuildCheckScreen"); Call("BuildMarks", CableEnd.Device);
            Call("SetTitle", "Reader end", "Door 1 reader · end 2 of 2"); ready = true;
            reader.Next.Enqueue(Reading(new[] { 0,1,2,3 }, .99f));
            app.StartCoroutine((IEnumerator)Call("ReaderSecond"));
            yield return WaitButton("Check the wiring");
            Press("Check the wiring");
            yield return WaitTitle("Check 4 wires yourself");
            Assert(Button("Read again") != null, "all-amber verdict keeps a retry button");
            Assert(Button("Finish") == null, "uncertain verdict cannot finish");
            yield return new WaitForSecondsRealtime(.35f);
            Capture("reader-amber.png");

            // A retry fails completely, then succeeds with a different wiring. Both paths must remain recoverable.
            reader.Next.Enqueue(new DeviceEndReading(new[] { -1,-1,-1,-1 }, new float[4]));
            Press("Read again");
            yield return WaitTitle("Could not read this time");
            Assert(Button("Read again") != null, "failed retry keeps its retry button");
            Assert(Button("Check again") == null, "failed retry cannot save a reading");
            Assert(view.Anchors.Count == 0, "failed retry clears stale reader anchors");
            Assert(studyOperator.RewiredCount == 0, "plain retry does not rewire the WoZ bench");
            yield return new WaitForSecondsRealtime(.35f);
            Capture("reader-failed-retry.png");
            reader.Next.Enqueue(Reading(new[] { 0,1,3,2 }, .99f));
            Press("Read again");
            yield return WaitButton("Check again");
            Press("Check again");
            yield return WaitTitle("Check 4 wires yourself");
            CableRecord saved;
            Assert(((IRecordStore)Get("records")).TryGet(label.Key, out saved) && saved.Colours[2] == 3 && saved.Colours[3] == 2,
                "successful retry replaces the reader record with the fresh colours");
            Assert(reader.Count == 3, "retry actually requests new frames");
            Assert(studyOperator.RewiredCount == 0, "success after retry still does not simulate a fix");
            app.StopAllCoroutines();

            var record = new CableRecord(label, AxisCatalog.OsdpReaderOnReader1, new[] {0,1,2,3}, new bool[4], DateTime.Now);
            Set("record", record);
            var controller = ((ControllerRecord)Get("ctrlRecord")).AsReading();
            var check = RuleChecker.Check(record, controller); Set("check", check);
            var verdicts = VerdictCombiner.Evaluate(check, controller, (Opinion[])Call("RulesOnly"), .8f);
            Set("results", verdicts); Call("ReaderVerdictSheet"); yield return null;
            Assert(Button("Read again") != null && Button("Finish") != null, "correct verdict keeps finish and optional reread");
            verdicts[0].Verdict = Verdict.Check;
            Call("ReaderVerdictSheet"); yield return null;
            Assert(((TMP_Text)Get("sheetTitle")).text == "Check one wire yourself" && Button("Read again") != null,
                "single uncertain wire has a retry and singular title");
            record = new CableRecord(label, AxisCatalog.OsdpReaderOnReader1, new[] {0,1,3,2}, new bool[4], DateTime.Now);
            Set("record", record); check = RuleChecker.Check(record, controller); Set("check", check);
            Set("results", VerdictCombiner.Evaluate(check, controller, (Opinion[])Call("RulesOnly"), .8f));
            Call("ReaderVerdictSheet"); yield return null;
            Assert(Button("Read again") != null && Button("Rewired · check again") != null && Button("Finish") == null,
                "wrong wiring retains the physical-fix action alongside plain retry");

            record = new CableRecord(label, AxisCatalog.OsdpReaderOnReader1, new[] {0,1,2,3}, new bool[4], DateTime.Now);
            Set("record", record);
            var extraPin = new ControllerReading(new[] {1,0,2,3,6,-1,-1,-1}, new[] {.99f,.99f,.99f,.99f,.99f,.99f,.99f,.99f});
            check = RuleChecker.Check(record, extraPin); Set("check", check);
            verdicts = VerdictCombiner.Evaluate(check, extraPin, (Opinion[])Call("RulesOnly"), .8f);
            foreach (var result in verdicts) if (result.Pin == 5) result.Verdict = Verdict.Check;
            Set("results", verdicts); Call("ReaderVerdictSheet"); yield return null;
            Assert(Button("Go to the controller") != null && Button("Read again") != null && Button("Finish") == null,
                "uncertain controller-only pin has an actionable route instead of an invisible amber wire");

            // Exactly the partial reading seen in the live log: three uncertain 'no wire' answers and one red.
            reader.Next.Enqueue(new DeviceEndReading(new[] { -1,-1,0,-1 }, new[] { .73f,.76f,.82f,.69f }, Points()));
            Set("readColours", null); Set("readConfidence", null); Set("readEdited", null);
            bool confirmed = false;
            app.StartCoroutine(Confirm(() => confirmed = true));
            yield return WaitTitle("Check 3 wires");
            Assert(((IList)Call("Shown")).Count == 4, "partial reader result retains all four terminal rows");
            Assert(Call("DuplicateColour") == null, "multiple empty terminals do not count as duplicate wire colours");
            Press("Save reader end"); yield return null; yield return null;
            Assert(!confirmed, "uncertain no-wire readings cannot be silently saved");
            var content = (RectTransform)Get("sheetContent");
            content.GetChild(0).GetComponent<Button>().onClick.Invoke();
            yield return WaitText("Which colour is on +?");
            Assert(Get("modalOpen") is bool open && open, "no-wire row opens the colour correction dialog");
            app.StopAllCoroutines();

            // Completed evidence must not turn a new scan into the second end of the previous check.
            var store = (IRecordStore)Get("records");
            var completedController = (ControllerRecord)Get("ctrlRecord");
            store.Save(record); store.Save(completedController);
            var previous = Get("current");
            var stateField = previous.GetType().GetField("State");
            stateField.SetValue(previous, Enum.Parse(stateField.FieldType, "Verified"));
            Call("SelectCableForCheck", label, false);
            Assert(Get("record") == null && Get("ctrlRecord") == null, "completed pair is not reused for a new first end");
            Assert(!ReferenceEquals(previous, Get("current")) && stateField.GetValue(previous).ToString() == "Verified",
                "new check preserves the completed report's cable object");
            ControllerRecord savedController;
            Assert(!store.TryGet(label.Key, out saved) && !store.TryGet(label.Key, out savedController),
                "fresh check drops the old pair from persistent pairing evidence");
            // Both saved ends can also be present after restarting the app, without a session Cable entry.
            store.Save(record); store.Save(completedController);
            Call("SelectCableForCheck", label, false);
            Assert(Get("record") == null && Get("ctrlRecord") == null, "stored completed pair starts fresh after session reset");
            Set("record", record); store.Save(record);
            var diskPath = Path.Combine(output, "fresh-pair-records.json");
            var disk = new JsonRecordStore(diskPath);
            disk.Clear(); disk.Save(record);
            disk.Save(new ControllerRecord(label.AtEnd(CableEnd.Controller), AxisCatalog.OsdpReaderOnReader1,
                new[] { 1,0,2,3,-1,-1,-1,-1 }, new float[8], new bool[8], DateTime.Now));
            disk.Forget(label.Key); disk.Save(record);
            var reopened = new JsonRecordStore(diskPath);
            Assert(reopened.TryGet(label.Key, out saved) && !reopened.TryGet(label.Key, out savedController),
                "reopening a fresh unfinished check keeps only its new first end");
            Call("MarkOneEnd", Get("current"), CableEnd.Device, DateTime.Now);
            Call("SelectCableForCheck", label.AtEnd(CableEnd.Controller), false);
            Assert(Get("record") != null && Get("ctrlRecord") == null,
                "unfinished new check resumes its saved end without the previous opposite end");
            Call("SelectCableForCheck", label.AtEnd(CableEnd.Controller), true);
            Assert(Get("record") != null && Get("ctrlRecord") == null, "pairing does not reload stale opposite-end evidence");

            // Drive the real label/read flow again with the previously completed cable.
            stateField.SetValue(Get("current"), Enum.Parse(stateField.FieldType, "Verified"));
            Set("labels", new FoundLabel { Label = label });
            reader.Next.Enqueue(Reading(new[] { 0,1,2,3 }, .99f));
            Call("StartCheck", CableEnd.Device);
            yield return WaitButton("Save reader end");
            Assert(((TMP_Text)Get("stepLine")).text.Contains("end 1 of 2"), "new scan starts at end one");
            Assert(Get("snapshot") == null, "new first-end scan has no previous floating reference");
            app.StopAllCoroutines();

            // Losing the picture hides the markers, then a position-only read restores them automatically.
            Set("op", null); view.Live = true; app.alignEverySeconds = 10f;
            Set("waitingForInstaller", true);
            Call("AnchorMarks", CableEnd.Device, null, view.Latest); // no terminals in the initial placement
            view.Anchors.Clear(); Call("UpdateCheck");
            var marks = (List<PinMarker>)Get("marks");
            Assert(marks.TrueForAll(m => !m.Root.gameObject.activeSelf), "lost terminals hide their overlays");
            var originalColours = (int[])((int[])Get("readColours")).Clone();
            reader.Next.Enqueue(Reading(new[] { 3,2,1,0 }, .99f));
            int readsBefore = reader.Count;
            app.StartCoroutine((IEnumerator)Call("KeepMarksAligned"));
            yield return Until(() => reader.Count > readsBefore && view.Anchors.Count == 4, "automatic terminal recovery");
            Call("UpdateCheck");
            Assert(marks.TrueForAll(m => m.Root.gameObject.activeSelf), "returning to wiring restores all overlays without a tap");
            Assert(string.Join(",", originalColours) == string.Join(",", (int[])Get("readColours")),
                "overlay recovery does not change confirmed wire colours");
            app.StopAllCoroutines();
            yield return CheckRescan();
            yield return CheckEncoding();
#if ZXING_NET
            yield return CheckQrChoice();
#endif
            yield return CheckScanDock();
        }

#if ZXING_NET
        IEnumerator CheckQrChoice()
        {
            string controller = label.AtEnd(CableEnd.Controller).Payload;
            const string other = "IA|C02|D2|A1610.READER2|A4020E|DEV";
            const string unrelated = "https://example.com/device";
            var scanner = new QrLabelScanner();
            Set("labels", scanner);
            LabelScan scan = null;
            var pair = QrFrame(controller, other, unrelated);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            yield return scanner.Scan(pair, s => scan = s);
            watch.Stop();
            Assert(scan?.Choices?.Length == 2 && Array.Exists(scan.Choices, c => c.Label.Payload == controller) &&
                Array.Exists(scan.Choices, c => c.Label.Payload == other), "ZXing distinct project QR labels, ignoring a third unrelated QR");
            Assert(Array.TrueForAll(scan.Choices, c => c.FrameId == pair.Id && c.Corners.Length == 4) &&
                Mathf.Abs(scan.Choices[0].Corners[0].X - scan.Choices[1].Corners[0].X) > .35f,
                "QR candidates keep the original frame and distinct coordinates (" + watch.ElapsedMilliseconds + " ms editor coroutine)");
            foreach (var frame in new[] { QrFrame(controller), QrFrame(controller, unrelated), QrFrame(controller, controller) })
            {
                yield return scanner.Scan(frame, s => scan = s);
                Assert(scan.Status == LabelScanStatus.Found && scan.Label.Payload == controller && scan.Choices == null,
                    "one distinct cable label retains automatic scanning");
            }
            yield return scanner.Scan(QrFrame(unrelated), s => scan = s);
            Assert(scan.Status == LabelScanStatus.Unreadable, "unrelated QR alone remains unreadable");

            view.ScanFrame = pair;
            CableEnd? found = null;
            app.StartCoroutine((IEnumerator)Call("ScanLabel", CableEnd.Unknown, null, "", new Action<CableEnd>(e => found = e)));
            yield return Until(() => Get("labelPicker") != null, "multiple-QR picker");
            var picker = (RectTransform)Get("labelPicker");
            var texture = (Texture2D)Get("labelPickerTexture");
            int requests = view.ScanFrameRequests;
            var previewButtons = picker.Find("Safe/Frozen frame/Picture").GetComponentsInChildren<Button>();
            Assert(previewButtons.Length == 2 && texture.width == pair.Width && texture.height == pair.Height,
                "frozen image contains a tappable badge over each of two decoded QRs");
            foreach (var button in previewButtons)
            {
                var a = button.GetComponent<RectTransform>().anchorMin;
                Assert(Mathf.Abs(a.y - .66f) < .025f && (Mathf.Abs(a.x - .15f) < .025f || Mathf.Abs(a.x - .78f) < .025f),
                    "badge lines up with its QR on the frozen image");
            }
            view.ScanFrame = QrFrame(controller);
            yield return new WaitForSecondsRealtime(.2f);
            Assert(found == null && view.ScanFrameRequests == requests && ReferenceEquals(Get("labelPickerTexture"), texture),
                "scanner stops reading frames until the installer chooses");
            view.ScanFrame = pair;
            Array.Find(picker.GetComponentsInChildren<Button>(), b => b.name == "Cancel label selection").onClick.Invoke();
            yield return new WaitForSecondsRealtime(.2f);
            Assert(found == null && Get("labelPicker") == null && view.ScanFrameRequests > requests,
                "cancel resumes live scan without reopening on the same frozen frame");
            view.ScanFrame = QrFrame(controller);
            yield return Until(() => found.HasValue, "automatic single-label scan after cancel");
            Assert(found == CableEnd.Controller && Get("labelPicker") == null, "cancel releases the freeze and resumes live scan");

            view.ScanFrame = pair;
            found = null;
            app.StartCoroutine((IEnumerator)Call("ScanLabel", CableEnd.Unknown, null, "", new Action<CableEnd>(e => found = e)));
            yield return Until(() => Get("labelPicker") != null, "multiple-QR picker again");
            picker = (RectTransform)Get("labelPicker");
            previewButtons = picker.Find("Safe/Frozen frame/Picture").GetComponentsInChildren<Button>();
            Array.Find(previewButtons, b => b.GetComponent<RectTransform>().anchorMin.x > .5f).onClick.Invoke();
            yield return Until(() => found.HasValue, "selected reader reached normal scan completion");
            Assert(found == CableEnd.Device && ((CableLabel)Get("cable")).Payload == other &&
                view.AnchoredLabelFrame == pair.Id && view.Anchors[CameraKeys.Label].x > .5f,
                "right QR submits its own label, original frame and original coordinates");

            app.StartCoroutine((IEnumerator)Call("ScanLabel", CableEnd.Device, label.AtEnd(CableEnd.Controller), "",
                new Action<CableEnd>(_ => throw new Exception("Same-end label advanced"))));
            yield return Until(() => Get("labelPicker") != null, "picker during pairing");
            picker = (RectTransform)Get("labelPicker");
            previewButtons = picker.Find("Safe/Frozen frame/Picture").GetComponentsInChildren<Button>();
            Array.Find(previewButtons, b => b.GetComponent<RectTransform>().anchorMin.x < .5f).onClick.Invoke();
            yield return WaitTitle("This end is already saved");
            Assert(Get("labelPicker") == null, "selected QR still goes through existing pairing validation");
            app.StopAllCoroutines();

            const string fourth = "IA|C04|D4|A1610.READER2|A4020E|CTRL";
            var many = QrFrame(controller, other, "IA|C03|D3|A1610.READER1|A4020E|DEV", fourth);
            yield return scanner.Scan(many, s => scan = s);
            Assert(scan?.Choices?.Length == 4, "four project labels decode in one frame");
            LabelScan picked = null;
            app.StartCoroutine((IEnumerator)Call("PickLabel", many, scan.Choices, new Action<LabelScan>(item => picked = item)));
            yield return Until(() => Get("labelPicker") != null, "four-QR picker");
            picker = (RectTransform)Get("labelPicker");
            var options = (RectTransform)picker.Find("Safe/Label options");
            var preview = (RectTransform)picker.Find("Safe/Frozen frame");
            var toggle = Array.Find(picker.GetComponentsInChildren<Button>(), b => b.name == "Button Show 4 labels");
            var originalTexture = Get("labelPickerTexture");
            float collapsedInset = preview.offsetMin.y;
            Assert(!options.gameObject.activeSelf && toggle != null &&
                preview.GetComponentsInChildren<Button>().Length == 4, "details start folded and four image badges remain tappable");
            CaptureUi("qr-list-collapsed.png");
            toggle.onClick.Invoke();
            Canvas.ForceUpdateCanvases();
            var scroll = options.GetComponentInChildren<ScrollRect>();
            Assert(options.gameObject.activeSelf && scroll != null && scroll.content.rect.height > scroll.viewport.rect.height &&
                preview.offsetMin.y > collapsedInset, "expanded details reserve a bounded scroll area for four labels");
            CaptureUi("qr-list-expanded.png");
            toggle.onClick.Invoke();
            Assert(!options.gameObject.activeSelf && preview.offsetMin.y == collapsedInset &&
                ReferenceEquals(originalTexture, Get("labelPickerTexture")), "folding restores the image area and preserves the frozen frame");
            toggle.onClick.Invoke();
            scroll.verticalNormalizedPosition = 0;
            Canvas.ForceUpdateCanvases();
            var last = scroll.content.GetChild(3).GetComponent<Button>();
            var expected = scan.Choices[3];
            last.onClick.Invoke();
            yield return Until(() => picked != null, "last row selection");
            Assert(ReferenceEquals(picked, expected) && picked.FrameId == many.Id,
                "the last scrollable label submits its own original result");
            app.StopAllCoroutines();
            view.ScanFrame = null;
        }

        static CameraFrame QrFrame(params string[] labels)
        {
            const int width = 800, height = 460, size = 180;
            var pixels = new byte[width * height * 4];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = 255;
            var writer = new ZXing.QrCode.QRCodeWriter();
            int[] left = { 30, 534, 286, 534 };
            for (int n = 0; n < labels.Length; n++)
            {
                var qr = writer.encode(labels[n], ZXing.BarcodeFormat.QR_CODE, size, size);
                int top = n < 2 ? 66 : 246;
                for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    if (!(n == 1 ? qr[y, size - 1 - x] : qr[x, y])) continue;
                    int i = ((height - 1 - top - y) * width + left[n] + x) * 4;
                    pixels[i] = pixels[i + 1] = pixels[i + 2] = 0;
                }
            }
            return new CameraFrame { Id = 400 + labels.Length, Width = width, Height = height,
                Format = FramePixels.Rgba32, Pixels = pixels };
        }
#endif

        IEnumerator CheckScanDock()
        {
            var savedCable = Call("CableFor", label);
            Call("MarkOneEnd", savedCable, CableEnd.Controller, DateTime.Now);
            CableLabel.TryParse("IA|C02|D2|A1610.READER2|A4020E|DEV", out var other);
            var second = Call("CableFor", other);
            Call("MarkOneEnd", second, CableEnd.Device, DateTime.Now.AddMinutes(-1));
            var store = (IRecordStore)Get("records");
            Assert(store.TryGet(label.Key, out ControllerRecord saved), "pending check has a saved controller reading");
            store.Forget(label.Key);
            store.Save(saved);
            var secondSaved = new CableRecord(other, AxisCatalog.Resolve(other), new[] { 0, 1, 2, 3 }, new bool[4], DateTime.Now);
            store.Save(secondSaved);
            Call("ShowHome");
            yield return null;
            var screen = (RectTransform)Get("screen");
            var redCross = Array.Find(screen.GetComponentsInChildren<Button>(), b => b.name == "Scan a different cable");
            Assert(redCross != null && Array.Exists(screen.GetComponentsInChildren<TMP_Text>(), t => t.text == "Finish Door 1 reader"),
                "Finish card shows the red cross beside its title");
            CaptureUi("scan-finish.png");
            redCross.onClick.Invoke();
            yield return null;
            var buttons = screen.GetComponentsInChildren<Button>();
            var start = Array.Find(buttons, b => b.name == "Button Scan a cable");
            Assert(start != null && !Array.Exists(buttons, b => b.name == "Scan a different cable"),
                "red cross returns Home to Scan a cable without a red cross");
            Assert(((IList)Call("Pending")).Count == 2 &&
                store.TryGet(label.Key, out ControllerRecord kept) && ReferenceEquals(saved, kept) &&
                Array.Exists(screen.GetComponentsInChildren<TMP_Text>(), t => t.text == "Door 1 reader · controller end saved"),
                "switching cables preserves saved readings and unfinished Activity entries");
            CaptureUi("scan-new.png");
            var scanner = new FoundLabel { Label = label };
            Set("labels", scanner);
            reader.Next.Enqueue(Reading(new[] { 0, 1, 2, 3 }, .99f));
            start.onClick.Invoke();
            yield return Until(() => ((TMP_Text)Get("stepLine")).text.Contains("of 2"), "scan the opposite label after dismissing Finish");
            Assert(((TMP_Text)Get("stepLine")).text.Contains("end 1 of 2") && Get("ctrlRecord") == null,
                "Scan a cable after the cross starts at end one even for the same cable");
            Assert(store.TryGet(label.Key, out kept) && ReferenceEquals(saved, kept), "starting a new scan retains the old resumable reading until save");
            yield return WaitButton("Save reader end");
            app.GoHome();
            yield return null;
            var older = Array.Find(screen.GetComponentsInChildren<Button>(), b => b.name == "Event" &&
                Array.Exists(b.GetComponentsInChildren<TMP_Text>(), t => t.text == "Door 2 reader · reader end saved"));
            Assert(older != null, "older unfinished cable is still available in Activity after leaving a new scan");
            older.onClick.Invoke();
            yield return WaitTitle("This is another cable");
            Assert(ReferenceEquals(Get("record"), secondSaved) && ReferenceEquals(Get("current"), second),
                "Activity loads only the selected older cable and rejects another label");
            scanner.Label = other.AtEnd(CableEnd.Controller);
            reader.ControllerNext.Enqueue(new ControllerReading(new[] { 1, 0, 2, 3, -1, -1, -1, -1 }, new float[8]));
            Press("Scan again");
            yield return Until(() => ((TMP_Text)Get("stepLine")).text.Contains("end 2 of 2"), "selected unfinished cable accepts its remaining end");
            Assert(((CableLabel)Get("cable")).Payload == scanner.Label.Payload && ReferenceEquals(Get("record"), secondSaved),
                "selected pending cable resumes at its second end");
            app.GoHome();
            yield return null;
            scanner.Label = label;
            reader.Next.Enqueue(Reading(new[] { 0, 1, 2, 3 }, .99f));
            Array.Find(screen.GetComponentsInChildren<Button>(), b => b.name == "Button Scan a cable").onClick.Invoke();
            yield return WaitButton("Save reader end");
            Press("Save reader end");
            yield return Until(() => store.TryGet(label.Key, out CableRecord _), "save a new first end for the same cable");
            Assert(!store.TryGet(label.Key, out ControllerRecord _) &&
                store.TryGet(other.Key, out CableRecord otherReading) && ReferenceEquals(otherReading, secondSaved),
                "saving the fresh first end replaces only that cable's older progress");
            app.GoHome();
            yield return null;
            Assert(Array.Exists(screen.GetComponentsInChildren<Button>(), b => b.name == "Scan a different cable"),
                "saving a first end restores the Finish action");
        }

        void CaptureUi(string filename)
        {
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null) Capture(filename);
        }

        IEnumerator CheckRescan()
        {
            app.burstFrames = 1;
            view.ReadyAt = Time.unscaledTime + .2f;
            CameraFrame fresh = null;
            yield return (IEnumerator)Call("SharpFrame", new Action<CameraFrame>(f => fresh = f));
            Assert(fresh != null && fresh.Pixels != null && fresh.Timestamp >= view.ReadyAt,
                "rescan waits for fresh asynchronous pixels before reading");
            view.Unavailable = true;
            yield return (IEnumerator)Call("SharpFrame", new Action<CameraFrame>(f => fresh = f));
            Assert(fresh == null, "unavailable camera times out without an empty-terminal reading");
            view.Unavailable = false;

            Set("atController", true); Set("useSecondOpinion", false);
            Call("BuildMarks", CableEnd.Controller);
            Call("SetTitle", "Controller end", "Door 1 reader · end 2 of 2");
            var rule = AxisCatalog.OsdpReaderOnReader1;
            var confidence = new[] {.99f,.99f,.99f,.99f,.99f,.99f,.99f,.99f};
            var saved = new ControllerRecord(label.AtEnd(CableEnd.Controller), rule,
                new[] {1,0,3,2,-1,-1,-1,-1}, confidence, new bool[8], DateTime.Now);
            var device = new CableRecord(label, rule, new[] {0,1,2,3}, new bool[4], DateTime.Now);
            Set("record", device); Set("ctrlRecord", saved); Set("readFailed", false);
            var store = (IRecordStore)Get("records"); store.Save(saved);
            var check = RuleChecker.Check(device, saved.AsReading()); Set("check", check);
            var verdicts = VerdictCombiner.Evaluate(check, saved.AsReading(), new Opinion[8], 1f);
            Set("results", verdicts);
            var previous = new ImagePoint[8]; var next = new ImagePoint[8];
            for (int i = 0; i < 8; i++) { previous[i] = new ImagePoint(.4f,.3f+i*.04f); next[i] = new ImagePoint(.6f,.3f+i*.04f); }
            Call("AnchorMarks", CableEnd.Controller, previous, view.Latest);
            foreach (var result in verdicts) Call("ApplyResult", result);

            reader.ControllerNext.Enqueue(new ControllerReading(new[] {-1,-1,-1,-1,-1,-1,-1,-1}, new float[8]));
            view.ReadyAt = Time.unscaledTime + .2f;
            app.StartCoroutine((IEnumerator)Call("ControllerResultsLoop"));
            yield return WaitButton("Check again"); Press("Check again"); yield return null;
            Assert(view.Anchors.Count == 8 && view.Anchors["pin:1"].x == .4f, "pending rescan retains the last successful pin positions");
            Assert(((CanvasGroup)Get("sheetGroup")).alpha == 1f, "rescan does not fade an already-open sheet");
            yield return WaitTitle("Could not read this time");
            ControllerRecord after;
            Assert(store.TryGet(label.Key, out after) && ReferenceEquals(after,saved) && ReferenceEquals(Get("ctrlRecord"),saved),
                "failed rescan preserves the saved and in-session controller readings");
            Assert(!Array.Exists(((RectTransform)Get("sheetContent")).GetComponentsInChildren<TMP_Text>(), t => t.text == "No wire"),
                "read failure never renders actual empty-terminal verdict rows");
            Assert(view.Anchors.Count == 8, "failed rescan keeps the previous markers");
            yield return new WaitForSecondsRealtime(.35f); Capture("controller-read-failed.png");

            reader.ControllerNext.Enqueue(new ControllerReading(new[] {1,0,2,3,-1,-1,-1,-1}, confidence, next));
            view.ReadyAt = Time.unscaledTime + .2f;
            Press("Read again"); yield return null;
            Assert(view.Anchors["pin:1"].x == .4f, "retry retains previous positions until success");
            yield return WaitTitle("All 4 wires correct");
            Assert(store.TryGet(label.Key,out after) && after.PinColours[2] == 2 && view.Anchors["pin:1"].x == .6f,
                "successful retry replaces positions and saves the fresh colours");
            yield return new WaitForSecondsRealtime(.35f); Capture("controller-read-recovered.png");
            app.StopAllCoroutines();
            reader.ControllerNext.Enqueue(new ControllerReading(new[] {-1,-1,-1,-1,-1,-1,-1,-1}, confidence, next));
            yield return (IEnumerator)Call("RunCheck", false);
            Assert(!(bool)Get("readFailed") && store.TryGet(label.Key,out after) && Array.TrueForAll(after.PinColours,c=>c == -1),
                "a successful genuinely empty reading remains a valid reading");
        }

        IEnumerator CheckEncoding()
        {
            var pixels = new byte[64 * 64 * 4];
            for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
            {
                int i = (y * 64 + x) * 4;
                pixels[i] = (byte)(y < 32 ? 255 : 0);
                pixels[i + 2] = (byte)(y < 32 ? 0 : 255); pixels[i + 3] = 255;
            }
            var frame = new CameraFrame { Width = 64, Height = 64, Format = FramePixels.Rgba32, Pixels = pixels };
            var client = new PerceptionClient("http://unused");
            PerceptionClient.ImagePayload first = null, second = null;
            yield return client.EncodeAsync(frame, value => first = value);
            yield return client.EncodeAsync(frame, value => second = value);
            Assert(first != null && ReferenceEquals(first, second), "read and comparison share one worker-encoded image");
            var texture = new Texture2D(2, 2);
            Assert(texture.LoadImage(Convert.FromBase64String(first.data_b64)), "worker JPEG decodes");
            Assert(texture.width == 64 && texture.height == 64 && texture.GetPixel(16, 8).r > .8f &&
                texture.GetPixel(16, 56).b > .8f, "worker JPEG preserves image dimensions and bottom-up orientation");
            Destroy(texture);
        }

        IEnumerator Confirm(Action done) { yield return (IEnumerator)Call("ConfirmWires", "Save reader end"); done(); }
        IEnumerator WaitButton(string name) { yield return Until(() => Button(name) != null, "button " + name); }
        IEnumerator WaitTitle(string text) { yield return Until(() => ((TMP_Text)Get("sheetTitle")).text == text, "title " + text); yield return null; }
        IEnumerator WaitText(string text) { yield return Until(() => Array.Exists(FindObjectsByType<TextMeshProUGUI>(FindObjectsSortMode.None), t => t.text == text), text); }
        IEnumerator Until(Func<bool> ready, string name)
        {
            float deadline = Time.realtimeSinceStartup + 12f;
            while (!ready()) { if (Time.realtimeSinceStartup > deadline) throw new Exception("Timed out: " + name); yield return null; }
            yield return null; // allow Destroy from the previous sheet to complete
        }
        Button Button(string text)
        {
            foreach (var b in ((RectTransform)Get("sheetButtons")).GetComponentsInChildren<Button>())
                if (b.gameObject.activeInHierarchy && b.GetComponentInChildren<TMP_Text>().text == text) return b;
            return null;
        }
        void Press(string name) { var b = Button(name); Assert(b != null, "tap " + name); b.onClick.Invoke(); }
        object Get(string name) { return typeof(InstallerApp).GetField(name, Private).GetValue(app); }
        void Set(string name, object value) { typeof(InstallerApp).GetField(name, Private).SetValue(app, value); }
        object Call(string name, params object[] args) { return typeof(InstallerApp).GetMethod(name, Private).Invoke(app, args); }
        void Assert(bool yes, string name) { if (!yes) throw new Exception("Reader flow regression: " + name); passed.Add("PASS " + name); }

        void Capture(string filename)
        {
            var cam = new GameObject("UI evidence camera", typeof(Camera)).GetComponent<Camera>();
            cam.transform.position = new Vector3(0,0,-10); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.gray;
            var target = new RenderTexture(540,1200,24); target.Create(); cam.targetTexture = target;
            var canvas = (Canvas)Get("canvas"); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 1;
            Canvas.ForceUpdateCanvases();
            var sheetControls = Get("sheetButtons") as RectTransform;
            foreach (var b in sheetControls != null ? sheetControls.GetComponentsInChildren<Button>() : Array.Empty<Button>())
            {
                var corners = new Vector3[4]; b.GetComponent<RectTransform>().GetWorldCorners(corners);
                foreach (var corner in corners) { var vp = cam.WorldToViewportPoint(corner); Assert(vp.y >= 0 && vp.y <= 1, "retry button lies inside viewport"); }
            }
            cam.Render(); var previous = RenderTexture.active; RenderTexture.active = target;
            var image = new Texture2D(540,1200,TextureFormat.RGB24,false); image.ReadPixels(new Rect(0,0,540,1200),0,0); image.Apply();
            File.WriteAllBytes(Path.Combine(output,filename), image.EncodeToPNG()); RenderTexture.active = previous;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.worldCamera = null;
            Destroy(image); Destroy(cam.gameObject); target.Release(); Destroy(target);
        }
        static ImagePoint[] Points() { return new[] { new ImagePoint(.35f,.4f),new ImagePoint(.45f,.4f),new ImagePoint(.55f,.4f),new ImagePoint(.65f,.4f) }; }
        static DeviceEndReading Reading(int[] colours, float confidence) { return new DeviceEndReading(colours, new[] { confidence,confidence,confidence,confidence }, Points()); }

        sealed class Reader : IWireReader
        {
            public int Count; public readonly Queue<DeviceEndReading> Next = new Queue<DeviceEndReading>();
            public readonly Queue<ControllerReading> ControllerNext = new Queue<ControllerReading>();
            public IEnumerator ReadDeviceEnd(UsageRule r, CableLabel c, CameraFrame f, Action<DeviceEndReading> done) { Count++; yield return null; done(Next.Dequeue()); }
            public IEnumerator ReadControllerEnd(UsageRule r, CableLabel c, CameraFrame f, Action<ControllerReading> done)
            { yield return new WaitForSecondsRealtime(.2f); done(ControllerNext.Dequeue()); }
        }
        sealed class UnknownOpinion : ISecondOpinion
        { public IEnumerator Compare(CableRecord r, CameraFrame d, CameraFrame c, Action<Opinion[]> done) { yield return null; var opinions = new Opinion[8]; for (int i = 0; i < opinions.Length; i++) opinions[i] = Opinion.Unknown; done(opinions); } }
        sealed class View : ICameraView
        {
            public readonly Dictionary<string,Vector2> Anchors = new Dictionary<string,Vector2>(); long id;
            public bool Live;
            public float ReadyAt;
            public bool Unavailable;
            public CableEnd ShownEnd;
            public bool SeeThrough => false; public Vector2 LabelHint => Vector2.one * .5f; public float MarkerScale => 1;
            public CameraFrame ScanFrame;
            public int ScanFrameRequests;
            public long AnchoredLabelFrame;
            public CameraFrame Latest
            {
                get
                {
                    if (ScanFrame != null) { ScanFrameRequests++; return ScanFrame; }
                    return Live && !Unavailable && Time.unscaledTime >= ReadyAt
                ? new CameraFrame { Id = ++id, Timestamp = Time.unscaledTimeAsDouble, Format = FramePixels.Rgba32, Width = 1, Height = 1, Pixels = new byte[4] }
                : new CameraFrame { Id = ++id };
                }
            }
            public RectTransform Attach(RectTransform p) { var r = UiKit.Rect("Test camera",p); UiKit.Stretch(r); return r; }
            public void Detach() { } public void Tick() { } public void ShowEnd(CableEnd e) { ShownEnd = e; Anchors.Clear(); }
            public void ClearAnchors() { Anchors.Clear(); }
            public void Anchor(string key, ImagePoint p, CameraFrame f)
            {
                Anchors[key] = new Vector2(p.X,p.Y);
                if (key == CameraKeys.Label) AnchoredLabelFrame = f.Id;
            }
            public bool TryGetPosition(string key, out Vector2 p) { return Anchors.TryGetValue(key,out p); }
            public EndSnapshot Snapshot(CableEnd e, ImagePoint[] p) { return new EndSnapshot { End = e }; }
        }
        sealed class FoundLabel : ILabelScanner
        {
            public CableLabel Label;
            public IEnumerator Scan(CameraFrame frame, Action<LabelScan> done)
            { yield return null; done(new LabelScan { Status = LabelScanStatus.Found, Label = Label }); }
        }
        sealed class Operator : IStudyOperator
        {
            public int RewiredCount; public CableEnd StartEnd { get; set; } public string[] FaultNames => new string[0]; public int Fault => 0;
            public bool StartWithoutLabel { get; set; } public bool ShowOperatorKeys { get; set; }
            public void ChooseFault(int i) { } public void SessionReset() { } public void BeginCheck() { } public void LabelAttached() { }
            public void Rewired(CableRecord r) { } public void RewiredAtDevice() { RewiredCount++; }
            public CableLabel Prefill(IRecordStore s, out EndSnapshot shot) { shot = null; return null; }
        }
    }
}
#endif
