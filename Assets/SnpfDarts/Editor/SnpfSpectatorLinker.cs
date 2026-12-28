using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SnpfDartsEditor
{
    // Links boards without a game to the nearest game in their scene; assigned boards are never touched.
    public static class SnpfSpectatorLinker
    {
        [MenuItem("Snpf Darts/Link Spectator Boards")]
        public static void LinkMenu()
        {
            int orphans;
            int linked = LinkOpenScenes(out orphans);
            string message = linked + " spectator board(s) linked to the nearest darts game.";
            if (orphans > 0) message += " " + orphans + " board(s) have no darts game in their scene yet.";
            Debug.Log("[SnpfDarts] " + message);
            EditorUtility.DisplayDialog("Snpf Darts", message, "OK");
        }

        // Bakes links into the loaded scenes; orphans counts boards with no game to link to.
        public static int LinkOpenScenes(out int orphans)
        {
            int linked = 0;
            orphans = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (!scene.isLoaded) continue;
                int noGame;
                linked += LinkScene(scene, true, out noGame);
                orphans += noGame;
            }
            return linked;
        }

        // Order -100 runs before UdonSharp copies proxy data to Udon (order 0); nothing is saved.
        [PostProcessScene(-100)]
        public static void LinkOnSceneBuild()
        {
            int noGame;
            LinkScene(SceneManager.GetActiveScene(), false, out noGame);
        }

        private static int LinkScene(Scene scene, bool bake, out int noGame)
        {
            noGame = 0;
            List<SnpfDartsSpectatorBoard> boards = new List<SnpfDartsSpectatorBoard>();
            List<SnpfDartsGame> games = new List<SnpfDartsGame>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                boards.AddRange(root.GetComponentsInChildren<SnpfDartsSpectatorBoard>(true));
                games.AddRange(root.GetComponentsInChildren<SnpfDartsGame>(true));
            }

            int linked = 0;
            foreach (SnpfDartsSpectatorBoard board in boards)
            {
                if (board.game != null) continue;
                SnpfDartsGame nearest = Nearest(board.transform.position, games);
                if (nearest == null)
                {
                    noGame++;
                    continue;
                }
                if (bake)
                {
                    SerializedObject so = new SerializedObject(board);
                    so.FindProperty("game").objectReferenceValue = nearest;
                    so.ApplyModifiedProperties();
                    EditorSceneManager.MarkSceneDirty(scene);
                }
                else
                {
                    board.game = nearest;
                }
                linked++;
            }
            return linked;
        }

        private static SnpfDartsGame Nearest(Vector3 position, List<SnpfDartsGame> games)
        {
            SnpfDartsGame best = null;
            float bestSqr = float.MaxValue;
            foreach (SnpfDartsGame game in games)
            {
                Vector3 at = game.board != null && game.board.boardTransform != null ? game.board.boardTransform.position : game.transform.position;
                float sqr = (at - position).sqrMagnitude;
                if (sqr < bestSqr)
                {
                    bestSqr = sqr;
                    best = game;
                }
            }
            return best;
        }
    }
}
