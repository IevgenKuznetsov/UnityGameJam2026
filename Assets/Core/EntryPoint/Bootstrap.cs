using Core.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;

namespace Core.EntryPoint
{
    public class Bootstrap : MonoBehaviour
    {
        [SerializeField] private string _defaultScene = "MainMenu";
        private ISceneManagementService _sceneController;

        [Inject]
        public void Construct(ISceneManagementService sceneController)
        {
            DontDestroyOnLoad(this);
            _sceneController = sceneController;
            StartGame();
        }

        private void StartGame()
        {
            _sceneController.LoadScene(_defaultScene, LoadSceneMode.Single);
        }
    }
}