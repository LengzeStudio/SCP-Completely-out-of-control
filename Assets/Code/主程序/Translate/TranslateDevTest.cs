using UnityEngine;

public class TranslateDevTest : MonoBehaviour
{
    public string textKey;
    public void OnClick()
    {
        PlayerPrefs.SetString("Language", textKey);
        Translate.Instance.Reload();
    }
}
