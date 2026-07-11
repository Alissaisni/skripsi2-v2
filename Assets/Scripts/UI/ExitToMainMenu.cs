using UnityEngine;

public class ExitToMainMenu : MonoBehaviour
{
    public void Exit()
    {
        Loader.Load(Loader.Scene.MainMenuScene);
    }
}
