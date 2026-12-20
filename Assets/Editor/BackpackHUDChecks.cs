using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
public static class BackpackHUDChecks
{
    const string Request = "Temp/BackpackHUDChecks.request";
    static readonly StringBuilder report = new StringBuilder();
    static bool running;
    static BackpackHUDChecks()
    {
        EditorApplication.update += () =>
        {
            if (running || !File.Exists(Request) || EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (!EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.isPlaying = true; return; }
        };
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !File.Exists(Request)) return;
            File.Delete(Request);
            EditorApplication.delayCall += Run;
        };
    }

    [MenuItem("The Hucer/Player/Check backpack HUD")]
    public static void RequestChecks() => File.WriteAllText(Request, "");
    static void Check(bool value, string message) { if (!value) throw new InvalidOperationException(message); }

    static void Run()
    {
        running = true;
        report.Clear();
        try
        {
            var player = UnityEngine.Object.FindFirstObjectByType<MinhPlayerController>();
            Check(player && player.Backpack, "Missing player or HUD");
            var hud = player.Backpack;
            foreach (string name in new[] { "wheel", "selected", "flashlight", "item" })
                Check(Resources.Load<Texture2D>("BackpackHUD/" + name), "Missing " + name);
            foreach (string name in new[] { "BeVietnamPro-Regular", "BeVietnamPro-SemiBold" })
            {
                var font = Resources.Load<Font>("BackpackHUD/" + name);
                Check(font, "Missing font");
                foreach (char c in "ĐÈN PIN Ô TRỐNG BA LÔ Ắ Ằ Ẵ Ặ Ế Ề Ễ Ệ Ớ Ờ Ỡ Ợ Ứ Ừ Ữ Ự")
                    Check(font.HasCharacter(c), "Missing Vietnamese glyph " + c);
            }
            report.AppendLine("PASS: artwork and both fonts load; Vietnamese glyphs present.");
            for (int i=0;i<12;i++)
            {
                float a=i*30*Mathf.Deg2Rad;
                Check(RadialInventoryHUD.SlotFromDirection(new Vector2(Mathf.Sin(a),Mathf.Cos(a))*200,85)==i,"Wrong direction "+i);
                a=(i*30+14.9f)*Mathf.Deg2Rad;
                Check(RadialInventoryHUD.SlotFromDirection(new Vector2(Mathf.Sin(a),Mathf.Cos(a))*200,85)==i,"Boundary before "+i);
                a=(i*30+15.1f)*Mathf.Deg2Rad;
                Check(RadialInventoryHUD.SlotFromDirection(new Vector2(Mathf.Sin(a),Mathf.Cos(a))*200,85)==(i+1)%12,"Boundary after "+i);
            }
            Check(RadialInventoryHUD.SlotFromDirection(Vector2.zero,85)==-1 && RadialInventoryHUD.SlotFromDirection(Vector2.one,85)==-1,"Neutral zone");
            report.AppendLine("PASS: all 12 directions, both sides of each boundary, wraparound and neutral center.");
            var keyboardBefore=Keyboard.current;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            var update=typeof(MinhPlayerController).GetMethod("Update",BindingFlags.Instance|BindingFlags.NonPublic);
            try
            {
                void SendKeys(params Key[] keys)
                {
                    keyboard.MakeCurrent();
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));
                    InputSystem.Update(); update.Invoke(player,null);
                }
                SendKeys(Key.Tab); Check(hud.IsOpen && Cursor.visible && Cursor.lockState==CursorLockMode.None,"Tab open/cursor");
                SendKeys(); SendKeys(Key.Tab); Check(!hud.IsOpen,"Tab close");
                SendKeys(); SendKeys(Key.Tab); SendKeys(); SendKeys(Key.Escape);
                Check(!hud.IsOpen && !player.IsPaused,"Escape must close backpack first");
                SendKeys(); SendKeys(Key.Escape); Check(player.IsPaused,"Pause still opens");
                SendKeys(); SendKeys(Key.Tab); Check(player.IsPaused && !hud.IsOpen,"Tab must not open over pause");
                SendKeys(); SendKeys(Key.Escape); SendKeys();
            }
            finally { InputSystem.RemoveDevice(keyboard); if(keyboardBefore!=null) keyboardBefore.MakeCurrent(); }
            report.AppendLine("PASS: actual Input System Tab toggles, Escape closes first, pause remains exclusive.");
            Check(player.Collect("flashlight"),"Collect flashlight");
            hud.SetOpen(true);
            var before=player.transform.position; var rotation=player.view.transform.rotation;
            var move=typeof(MinhPlayerController).GetMethod("MovePlayer",BindingFlags.Instance|BindingFlags.NonPublic);
            move.Invoke(player,new object[]{Vector2.up,true,1f});
            bool beam=player.flashlight.enabled;
            player.UsePrimaryAction();
            Check(player.transform.position==before && player.view.transform.rotation==rotation && player.flashlight.enabled==beam,"Input leaked into gameplay");
            Check(player.GetInteractionTarget()==null && !player.StandUp(),"Interaction while browsing");
            Check(Time.timeScale==1,"HUD changed time scale");
            hud.UpdatePointer(new Vector2(Screen.width/2f,Screen.height));
            Check(hud.SelectedSlot==0 && hud.SelectedItemId=="flashlight","Occupied center item");
            hud.UpdatePointer(new Vector2(Screen.width,Screen.height/2f));
            Check(hud.SelectedSlot==3 && hud.SelectedItemId==null,"Empty slot has stale item");
            report.AppendLine("PASS: occupied/empty center states; movement, E and flashlight action blocked; world time unchanged.");
            hud.SetOpen(false);
            while(player.Inventory.Count<12) Check(player.Collect("test_item"),"Capacity fill");
            var pickup=new GameObject("HUD_Capacity_Check").AddComponent<WorldInteractable>();
            pickup.action=WorldInteractable.Interaction.Pickup; pickup.itemId="overflow";
            Check(!pickup.TryInteract(player) && pickup.available && pickup.gameObject.activeSelf && player.Inventory.Count==12,"Full bag destroyed pickup");
            UnityEngine.Object.DestroyImmediate(pickup.gameObject);
            // Test-only items must never enter the real save or the preview.
            var inventory=(System.Collections.Generic.List<string>)typeof(MinhPlayerController).GetField("inventory",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(player);
            inventory.Clear(); inventory.Add("flashlight");
            report.AppendLine("PASS: 12-slot capacity; a rejected pickup remains available in the world. No real save was written.");
            // Freeze only the controller while capturing, so the real desktop mouse cannot change the preview.
            player.enabled=false;
            hud.SetOpen(true);
            hud.UpdatePointer(new Vector2(Screen.width/2f,Screen.height*.78f));
            var gameView=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");
            EditorWindow.GetWindow(gameView).Focus();
            double start=EditorApplication.timeSinceStartup;
            int captured=0;
            void Poll()
            {
                if(EditorApplication.timeSinceStartup-start<1) return;
                if(captured==0)
                {
                    Directory.CreateDirectory("Scene01_Review");
                    ScreenCapture.CaptureScreenshot(Path.GetFullPath("Scene01_Review/BackpackHUD_Occupied.png"));
                    captured=1; return;
                }
                if(EditorApplication.timeSinceStartup-start<2) return;
                if(captured==1)
                {
                    hud.UpdatePointer(new Vector2(Screen.width*.8f,Screen.height/2f));
                    captured=2; return;
                }
                if(EditorApplication.timeSinceStartup-start<2.7) return;
                if(captured==2)
                {
                    ScreenCapture.CaptureScreenshot(Path.GetFullPath("Scene01_Review/BackpackHUD_Empty.png"));
                    captured=3; return;
                }
                if(EditorApplication.timeSinceStartup-start<3.5) return;
                EditorApplication.update-=Poll;
                File.WriteAllText("Temp/BackpackHUDChecks.complete.txt",report.ToString());
                Debug.Log("BACKPACK_HUD_CHECKS_OK\n"+report);
                EditorApplication.isPlaying=false; running=false;
            }
            EditorApplication.update+=Poll;
        }
        catch(Exception e)
        {
            File.WriteAllText("Temp/BackpackHUDChecks.error.txt",report+"\n"+e);
            Debug.LogException(e); EditorApplication.isPlaying=false; running=false;
        }
    }
}
