#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using ShadowFight2D.Core;
using ShadowFight2D.Arena;
using ShadowFight2D.UI;

namespace ShadowFight2D.Editor
{
    public static class SceneSetupHelper
    {
        [MenuItem("Shadow Fight/1-Click Scene Setup (Thiết lập Đấu Trường)", false, 1)]
        public static void SetupScene()
        {
            // Remove old placeholder objects
            GameObject oldP1 = GameObject.Find("Player1");
            if (oldP1 != null && oldP1.GetComponent<Fighters.FighterController>() == null)
            {
                Undo.DestroyObjectImmediate(oldP1);
            }
            GameObject oldGround = GameObject.Find("Ground");
            if (oldGround != null && oldGround.GetComponent<ArenaBuilder>() == null)
            {
                Undo.DestroyObjectImmediate(oldGround);
            }

            // Create GameManager if not exists
            GameManager gm = Object.FindAnyObjectByType<GameManager>();
            if (gm == null)
            {
                GameObject gmObj = new GameObject("ShadowFight_GameManager");
                gm = gmObj.AddComponent<GameManager>();
                Undo.RegisterCreatedObjectUndo(gmObj, "Create ShadowFight GameManager");
            }

            // Mark scene dirty
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[ShadowFight] Đã thiết lập xong Đấu Trường & GameManager! Hãy nhấn Play để trải nghiệm game ngay lập tức.");
        }
    }
}
#endif
