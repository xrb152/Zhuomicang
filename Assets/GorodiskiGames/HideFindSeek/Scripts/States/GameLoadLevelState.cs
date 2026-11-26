using Game.Config;
using Game.Level;
using Game.Managers;
using Game.UI.Hud;
using Injection;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.States
{
    public class GameLoadLevelState : GameState
    {
        [Inject] private GameConfig _config;
        [Inject] private Context _context;
        [Inject] private GameStateManager _gameStateManager;
        [Inject] private HudManager _hudManager;

        private int _level;

        public override void Initialize()
        {
            _hudManager.ShowAdditional<SplashScreenHudMediator>();

            var model = GameModel.Load(_config);
            _level = model.Level;

            var sceneCount = SceneManager.sceneCountInBuildSettings;
            if (_level >= sceneCount)
            {
                _level = 1;
                model.Level = _level;
                model.Save();
            }

            SceneManager.sceneLoaded += OnSceneLoaded;

            for (int i = 1; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                if (SceneManager.GetSceneByBuildIndex(i).isLoaded)
                {
                    SceneManager.UnloadSceneAsync(i);
                }
            }
            LoadScene();
        }

        public override void Dispose()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        public virtual void OnSceneLoaded(Scene scene, LoadSceneMode arg)
        {
            var level = FindLevelView(scene);

            if (null == level)
            {
                // 关卡根节点上取不到 LevelView 时，退一步在运行时补挂一个：
                // LevelView.Awake 会自己收集 Units / Cashes，补挂之后玩法链路依然成立。
                level = CreateLevelViewFallback(scene);
            }

            if (null == level)
            {
                Log.Error("[Level] 场景 " + scene.name + " 中找不到 LevelView，关卡引用为空，进入对局会失败。");
            }
            else
            {
                Log.Info("[Level] 关卡视图就绪：" + scene.name + " / " + level.name);
            }

            _context.Install(level);
            if (null != level)
            {
                _context.InstallByType(level, typeof(LevelView));
            }

            _gameStateManager.SwitchToState<GameMenuState>();
        }

        public virtual void LoadScene()
        {
            SceneManager.LoadScene(_level, LoadSceneMode.Additive);
        }

        private static LevelView FindLevelView(Scene scene)
        {
            var roots = scene.GetRootGameObjects();

            for (int i = 0; i < roots.Length; i++)
            {
                var view = roots[i].GetComponent<LevelView>();
                if (null != view)
                    return view;
            }

            for (int i = 0; i < roots.Length; i++)
            {
                var view = roots[i].GetComponentInChildren<LevelView>(true);
                if (null != view)
                    return view;
            }

            // 兜底：整场景（含已加载的其他场景）搜一遍，只认属于当前场景的那个。
            var all = Object.FindObjectsOfType<LevelView>();
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].gameObject.scene == scene)
                    return all[i];
            }

            return null;
        }

        private static LevelView CreateLevelViewFallback(Scene scene)
        {
            var roots = scene.GetRootGameObjects();

            GameObject candidate = null;

            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i].name == scene.name)
                {
                    candidate = roots[i];
                    break;
                }
            }

            if (null == candidate)
            {
                for (int i = 0; i < roots.Length; i++)
                {
                    if (roots[i].name.StartsWith("Level"))
                    {
                        candidate = roots[i];
                        break;
                    }
                }
            }

            if (null == candidate && roots.Length > 0)
            {
                candidate = roots[0];
            }

            if (null == candidate)
                return null;

            Log.Warning("[Level] 关卡根节点 " + candidate.name + " 上取不到 LevelView，运行时补挂。");
            return candidate.AddComponent<LevelView>();
        }
    }
}
