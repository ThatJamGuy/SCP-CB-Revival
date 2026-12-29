using UnityEngine;

[HelpURL("https://geom.io/bakery/wiki/index.php?title=Manual#Bakery_Caustic")]
public class BakeryCaustic : MonoBehaviour
{
	public Texture2D texture;
	public Color specularTint = new Color(1,1,1,1);

	[Range(0.0f, 1.0f)]
	public float smoothnessMul = 0.9f;
}

