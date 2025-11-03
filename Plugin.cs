using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Tilemaps;

namespace MortalGlory2_RangeFinder
{
    [BepInPlugin(GUID, "Range Finder", version)]
    [BepInProcess("MortalGlory2.exe")]
    public class Plugin : BaseUnityPlugin
    {
        public const string GUID = "neo.moralglory2.qol.rangeFinder";
        public const string version = "1.0.0";

        private static readonly Harmony harmony = new Harmony(GUID);

        internal static BepInEx.Logging.ManualLogSource log;



        static Dictionary<int, Tile> rangeTiles = new Dictionary<int, Tile>();

        private void Awake()
        {
            log = Logger;

            // very important. Without this the entry point MonoBehaviour gets destroyed
            DontDestroyOnLoad(gameObject);
            gameObject.hideFlags = HideFlags.HideAndDontSave;

            harmony.PatchAll();




        }

        private void OnDestroy()
        {

            if (harmony != null)
                harmony.UnpatchSelf();
        }


        KeyboardShortcut mouse1 = new KeyboardShortcut(KeyCode.Mouse1);

        void Update()
        {
            if (mouse1.IsDown())
            {
                if (ShopManager.instance != null 
                    && ShopManager.instance.ShopMainObject != null 
                    && ShopManager.instance.ShopMainObject.activeSelf)
                    ShopManager.instance.CloseShop();
                else if (BattlePreviewManager.instance != null
                    && BattlePreviewManager.instance.MainBattlePreview != null
                    && BattlePreviewManager.instance.MainBattlePreview.activeSelf)
                    BattlePreviewManager.instance.ToggleMainBattlePreview();
                else if (PlayerProgressUI.instance.PlayerProgressMainObject != null
                    && (PlayerInputReceiver.instance.CurrentlyActiveScene != ActiveScene.Battle 
                    || BattleSceneManager.instance.EndScreen.EndScreen.gameObject.activeSelf))
                    PlayerProgressUI.instance.ToggleInventory();
            }
        }



        [HarmonyPatch(typeof(PlayerInputReceiver), nameof(PlayerInputReceiver.Awake))]
        class PlayerInputReceiver_Patch
        {
            static void Postfix()
            {
                var action = PlayerInputReceiver.instance.Keybindings.FindAction("LineOfSight");
                if (action != null)
                {
                    action.AddBinding("<Mouse>/middleButton");
                    action.AddBinding("<Mouse>/backButton");

                }

            }
        }









        [HarmonyPatch(typeof(LineOfSightChecker), nameof(LineOfSightChecker.TurnOffLOSCheck))]
        class Off_Patch
        {
            static void Postfix()
            {
                DisplayRange_Patch.prevPos = new Vector2Int(-9999, -9999);
                DisplayRange_Patch.rangeRoot?.SetActive(false);

            }
        }




        [HarmonyPatch(typeof(UnitBattleManager), nameof(UnitBattleManager.HighlightTargetingAroundUnit))]
        class DisplayRange_Patch
        {
            public static Vector2Int prevPos = new Vector2Int(-9999, -9999);

            public static GameObject rangeRoot = null;

            static private Dictionary<Vector3Int, GameObject> textInstances = new Dictionary<Vector3Int, GameObject>();


            static void Init()
            {
                var utv = UnitTargetingVisualizer.instance;
                var tilemap = utv.TargetingLayerSecondaryOnTop;


                if (rangeRoot == null)
                {
                    var go = utv.transform.Find("rangeRoot")?.gameObject;
                    if (go == null)
                    {
                        log.LogDebug("initing");
                        go = new GameObject("rangeRoot");
                        go.transform.SetParent(utv.transform);


                        tilemap.CompressBounds();


                        for (int i = -10; i <= 30; i++)
                        {
                            for (int j = -10; j <= 30; j++)
                            {

                                var pos = new Vector3Int(i, j);

                                if (!BattleMapManager.instance.IsThisCellWithinTheArena((Vector2Int)pos))
                                    continue;

                                

                                Vector3 worldPos = tilemap.CellToWorld(pos) + tilemap.tileAnchor;
                                GameObject canvasGO = new GameObject("TileTextCanvas");
                                canvasGO.transform.position = worldPos;
                                canvasGO.transform.SetParent(go.transform);

                                Canvas canvas = canvasGO.AddComponent<Canvas>();
                                canvas.renderMode = RenderMode.WorldSpace;
                                canvas.sortingOrder = 10;

                                RectTransform rectTransform = canvas.GetComponent<RectTransform>();
                                rectTransform.sizeDelta = new Vector2(1, 1);

                                GameObject textGO = new GameObject("TileText");
                                textGO.transform.SetParent(canvasGO.transform);

                                TextMeshProUGUI tmp = textGO.AddComponent<TextMeshProUGUI>();
                                tmp.text = "";
                                tmp.fontSize = 0.25f;
                                tmp.alignment = TextAlignmentOptions.TopLeft;
                                tmp.color = Color.grey;

                                RectTransform textRect = textGO.GetComponent<RectTransform>();
                                textRect.sizeDelta = new Vector2(1, 1);
                                textRect.localPosition = Vector3.zero;

                                textInstances[pos] = canvasGO;
                            }
                        }
                    }

                    rangeRoot = go;
                }
                

            }

            static public void UpdateTileText(Vector3Int tilePos, string newText, Color color)
            {
                if (textInstances.TryGetValue(tilePos, out var canvasGO))
                {
                    var tmp = canvasGO.GetComponentInChildren<TextMeshProUGUI>();
                    if (tmp != null)
                    {
                        tmp.text = newText;
                        tmp.color = color;
                    }
                }
            }


            static void Postfix(Unit unit, Skill skill)
            {
                if (!skill?.name.StartsWith("009_DEBUG_LOSCheck") ?? true)
                    return;

                var maxRange = skill.Range;
                var utv = UnitTargetingVisualizer.instance;


                var unitPos = Vector2Int.RoundToInt(unit.transform.position);
                if (unitPos == prevPos)
                    return;

                prevPos = unitPos;

                Init();

                rangeRoot.SetActive(true);

                //log.LogDebug($"unit pos {unitPos}");
                for (int i = -maxRange; i <= maxRange; i++)
                {
                    for (int j = -maxRange; j <= maxRange; j++)
                    {
                        var tilePos = (Vector3Int)(unitPos + new Vector2Int(i, j));

                        //var cellWorldPos = tilemap.CellToWorld(tilePos) + tilemap.tileAnchor;

                        if (BattleMapManager.instance.IsThisCellWithinTheArena((Vector2Int)tilePos))
                        {

                            //log.LogDebug(tilePos);


                            var xDist = Math.Abs(tilePos.x - unitPos.x);
                            var yDist = Math.Abs(tilePos.y - unitPos.y);


                            Color color;
                            if (xDist == 0 || yDist == 0)
                                color = new Color(0.75f, 0.15f, 0f);
                            else if (xDist == yDist)
                                color = Color.yellow;
                            else
                                color = new Color(0.9f, 0.9f, 0.9f);

                            if (!UnitTargetingVisualizer.instance.TargetingLayer.HasTile(tilePos))
                            {
                                color = Color.Lerp(color, Color.black, 0.5f);
                            }

                            UpdateTileText(tilePos, Math.Max(xDist, yDist).ToString(), color);

                        }



                    }

                }


            }
        }


    }
}
