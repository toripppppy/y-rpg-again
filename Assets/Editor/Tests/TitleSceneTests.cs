using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public class TitleSceneTests
{
    [Test]
    public void 背景は縦横の比率を保って画面を埋める()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Title.unity", OpenSceneMode.Single);
        var fitter = Object.FindObjectOfType<AspectRatioFitter>();
        Rect picture = fitter.GetComponent<Image>().sprite.rect;
        Assert.AreEqual(AspectRatioFitter.AspectMode.EnvelopeParent, fitter.aspectMode);
        Assert.AreEqual(picture.width / picture.height, fitter.aspectRatio, 0.001f);
    }
}
