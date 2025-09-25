using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.VisualScripting.Antlr3.Runtime;
using UnityEngine;
using UnityEngine.UI;

public class HealthBar : MonoBehaviour
{
    public TMP_Text healthText;
    public static int currentHealth;
    public static int maxHealth;
    private Image healthBar;
    void Start()
    {
        
        healthBar = GetComponent<Image>();
    }

    
    void Update()
    {
        healthBar.fillAmount = (float)currentHealth/(float)maxHealth;
        healthText.text = currentHealth.ToString()+"/"+maxHealth.ToString();
    }
}
