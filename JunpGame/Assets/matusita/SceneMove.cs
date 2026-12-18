using UnityEngine;
using UnityEngine.SceneManagement;

public class SceneMove : MonoBehaviour
{
    // w’è‚µ‚½ƒV[ƒ“‚ÉˆÚ“®‚·‚é
    public void MoveScene(string sceneName)
    {
        SceneManager.LoadScene(sceneName);
    }
}