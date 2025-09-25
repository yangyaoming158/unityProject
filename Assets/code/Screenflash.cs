using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
public class Screenfalsh : MonoBehaviour
{
    public float flashtime;
    public Image image;
    public Color flashColor;
    private Color defaultColor;
    // Start is called before the first frame update
    void Start()
    {
        defaultColor = image.color;
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void FlashScreen()
    {
        StartCoroutine(Flash());
    }

    IEnumerator Flash()
    {
        image.color = flashColor;
        yield return new WaitForSeconds(flashtime);
        image.color = defaultColor;
    }

}
