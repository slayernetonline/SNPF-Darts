using UnityEditor;
using UnityEngine;

namespace SnpfDartsEditor
{
    // Scene-view helpers so the board, foul line and throw distance are easy to place in a world.
    public static class SnpfDartsGizmos
    {
        private const float StandardThrowDistance = 2.37f;

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void DrawGame(SnpfDartsGame game, GizmoType type)
        {
            if (game == null || game.board == null || game.board.boardTransform == null) return;
            Transform boardT = game.board.boardTransform;
            Handles.color = new Color(1f, 0.84f, 0.29f, 0.9f);
            Handles.DrawWireDisc(boardT.position, boardT.forward, 0.170f * boardT.lossyScale.x);
            Handles.DrawWireDisc(boardT.position, boardT.forward, 0.2255f * boardT.lossyScale.x);
            if (game.ocheLine == null) return;

            Transform oche = game.ocheLine;
            Gizmos.color = new Color(1f, 1f, 1f, 0.9f);
            Matrix4x4 old = Gizmos.matrix;
            Gizmos.matrix = oche.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, 0.005f, -0.025f), new Vector3(0.9f, 0.01f, 0.05f));
            Gizmos.matrix = old;

            Vector3 boardFloor = new Vector3(boardT.position.x, oche.position.y, boardT.position.z);
            Gizmos.color = new Color(0.3f, 0.8f, 1f, 0.8f);
            Gizmos.DrawLine(oche.position, boardFloor);
            float distance = Vector3.Distance(new Vector3(oche.position.x, 0f, oche.position.z), new Vector3(boardT.position.x, 0f, boardT.position.z));
            string label = "Throw distance " + distance.ToString("0.00") + " m";
            if (Mathf.Abs(distance - StandardThrowDistance) > 0.05f) label += " (WDF standard 2.37 m)";
            Handles.Label(Vector3.Lerp(oche.position, boardFloor, 0.5f) + Vector3.up * 0.05f, label);
        }

        [DrawGizmo(GizmoType.Selected | GizmoType.NonSelected)]
        private static void DrawPedestal(SnpfDartPedestal pedestal, GizmoType type)
        {
            if (pedestal == null) return;
            Gizmos.color = new Color(0.3f, 0.9f, 0.5f, 0.8f);
            Gizmos.DrawWireCube(pedestal.transform.position + new Vector3(0f, 1.0f, 0.02f), new Vector3(0.34f, 0.03f, 0.26f));
        }

        // Line to the board a selected spectator board follows (needs its Game field assigned).
        [DrawGizmo(GizmoType.Selected)]
        private static void DrawSpectator(SnpfDartsSpectatorBoard spectator, GizmoType type)
        {
            if (spectator == null || spectator.game == null || spectator.game.board == null || spectator.game.board.boardTransform == null) return;
            Gizmos.color = new Color(0.55f, 0.85f, 1f, 0.9f);
            Gizmos.DrawLine(spectator.transform.position, spectator.game.board.boardTransform.position);
        }
    }
}
