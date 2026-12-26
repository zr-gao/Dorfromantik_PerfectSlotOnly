using System.Collections.Generic;
using System.Linq;
using BepInEx;
using Dorfromantik;
using HarmonyLib;
using UnityEngine;

namespace PerfectSlotOnly
{
    [BepInPlugin(modGUID, modName, modVersion)]
    public class PerfectSlotOnlyBase : BaseUnityPlugin
    {
        private const string modGUID = "JG.PerfectSlotOnly";
        private const string modName = "Perfect Slot";
        private const string modVersion = "1.0.0";

        private static readonly Color DarkerBackgroundColor = new Color(0.4f, 0.4f, 0.4f, 1.0f);

        private readonly Harmony harmony = new Harmony(modGUID);

        private static PerfectSlotOnlyBase Instance;

        private static int minMatches = 1;

        // The threshold the highlights were last refreshed for; 0 while the mod is off.
        private static int appliedMinMatches;

        private static int availableSlots;

        [System.Runtime.InteropServices.DllImport("USER32.dll")] public static extern short GetKeyState(int nVirtKey);
        private static bool IsCapsLockOn => (GetKeyState(0x14) & 1) > 0;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }

            harmony.PatchAll(typeof(PerfectSlotOnlyBase));
        }

        private void Update()
        {
            if (IsCapsLockOn)
            {
                // Mouse3 and Mouse4 are the back and forward side buttons.
                if (Input.GetKeyDown(KeyCode.LeftBracket) || Input.GetKeyDown(KeyCode.Mouse3)) minMatches = Mathf.Max(1, minMatches - 1);
                if (Input.GetKeyDown(KeyCode.RightBracket) || Input.GetKeyDown(KeyCode.Mouse4)) minMatches = Mathf.Min(6, minMatches + 1);
            }

            int wanted = IsCapsLockOn ? minMatches : 0;
            if (wanted == appliedMinMatches) return;
            appliedMinMatches = wanted;

            // The game itself refreshes the slots only when the tile or the board changes.
            TilePlacer placer = FindObjectOfType<TilePlacer>();
            TileSlotPreviewer previewer = FindObjectOfType<TileSlotPreviewer>();
            if (placer != null && previewer != null) previewer.UpdateTileSlotValidity(placer.CurrentTile);
        }

        private void OnGUI()
        {
            if (!IsCapsLockOn) return;
            GUIStyle style = new GUIStyle(GUI.skin.label) { fontSize = 24 };
            GUI.Label(new Rect(20, Screen.height - 60, 700, 40), new GUIContent($"Matching sides: {minMatches}+   [ ]   Slots: {availableSlots}"), style);
        }

        private static bool IsSlotPerfectRot(TileSlot slot, Tile tile, int rot)
        {
            for (int i = 0; i < 6; i++)
            {
                Tile neighbor = slot.NeighborTiles[i];
                if (neighbor == null) continue;

                // Edge types, not element groups: a pre-placed tile has no groups until it is connected to the board.
                int side = (i - rot + 6) % 6;
                int neighborSide = (i + 3) % 6;
                List<GroupType> types = tile.GetEdgeTypes(side, Space.World);
                List<GroupType> neighborTypes = neighbor.GetEdgeTypes(neighborSide, Space.World);
                bool matches = types.Any(neighborTypes.Contains)
                    || (types.Count == 0 && neighborTypes.Count == 0)
                    || (types.Count == 0 && neighbor.GetHybridEdges(neighborSide, Space.World).Count > 0)
                    || (neighborTypes.Count == 0 && tile.GetHybridEdges(side, Space.World).Count > 0);
                if (!matches) return false;
            }
            return true;
        }
        private static bool IsSlotPerfect(TileSlot slot, Tile tile)
        {
            for (int i = 0; i < 6; i++)
            {
                if (IsSlotPerfectRot(slot, tile, i))
                {
                    return true;
                }
            }
            return false;
        }


        [HarmonyPatch(typeof(TileSlotPreviewer), "UpdateTileSlotValidity")]
        [HarmonyPostfix]
        private static void ShowPerfectSlotOnly(Tile newTile, Dictionary<Vector2Int, TileSlot> ___tileSlots, InputRouter ___inputRouter)
        {
            // Same early exit as the patched method: the matching-tile tool may be used on any slot.
            if (!IsCapsLockOn || newTile == null || ___inputRouter.ActiveTool == ToolId.MatchingTile) return;

            foreach (TileSlot value in ___tileSlots.Values)
            {
                // In a perfect slot every neighbor is a matching side. No neighbors: first tile of an empty board.
                int neighbors = value.NeighborTiles.Count(x => x != null);
                if ((neighbors > 0 && neighbors < minMatches) || !IsSlotPerfect(value, newTile))
                {
                    value.SetState(TileSlotState.Invalid);
                }
            }
            availableSlots = ___tileSlots.Values.Count(x => x.IsValid);
        }

        [HarmonyPatch(typeof(ChangeCameraBackgroundBasedOnFocus), "Update")]
        [HarmonyPostfix]
        static void UpdatePostfix(ref Material ___skyboxGradientMat)
        {

            if (IsCapsLockOn)
            {
                Color overideColor = DarkerBackgroundColor;
                Color.RGBToHSV(overideColor, out var H, out var S, out var V);
                Vector3 hsvOffsetColor2 = new Vector3(0f, -20f, 7f);
                Vector3 vector = new Vector3(H + hsvOffsetColor2.x / 100f, S + hsvOffsetColor2.y / 100f, V + hsvOffsetColor2.z / 100f);
                Color color2 = Color.HSVToRGB(vector.x, vector.y, vector.z);
                ___skyboxGradientMat.SetColor("_Color1", overideColor);
                ___skyboxGradientMat.SetColor("_Color2", color2);
            }
        }
    }
}
