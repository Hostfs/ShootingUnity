using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlayerHUD : MonoBehaviour
{
    [Header("Components")]
    [SerializeField]
    private PlayerStatus status;
    [SerializeField]
    private ManageGame manageGame;

    [Header("Weapon Base")]
    [SerializeField]
    private TextMeshProUGUI textWeaponName;
    [SerializeField]
    private Image imageWeaponIcon;
    [SerializeField]
    private Sprite[] spriteWeaponIcons;
    [SerializeField]
    private Vector2[] weaponSizeIcons;

    [Header("Ammo")]
    [SerializeField]
    private TextMeshProUGUI textAmmo;
    [Header("GrenadeAmmo")]
    [SerializeField]
    private TextMeshProUGUI textGrenadeAmmo;

    [Header("HP & BloodScreen UI")]
    [SerializeField]
    private TextMeshProUGUI textHP;
    [SerializeField]
    private Image imageBloodScreen;
    [SerializeField]
    private AnimationCurve curveBloodScreen;

    [Header("EnemyCount")]
    [SerializeField]
    private TextMeshProUGUI textEnemyCount;

    private WeaponSystem weapon;

    private void Awake()
    {
        // 각 컴포넌트가 null이 아닌 경우에만 리스너 등록
        if (status != null)
        {
            status.hpEvent.AddListener(UpdateHpHUD);
        }
        
        // manageGame이 null이 아닌 경우에만 적 수 갱신 리스너 등록
        if (manageGame != null)
        {
            manageGame.enemyCountEvent.AddListener(UpdateEnemyCountHUD);
        }
        
        // weapon은 SwitchingWeapon 메서드를 통해 초기화될 것이므로 여기서는 리스너 등록 안 함
    }

    public void SetupAllWeapon(WeaponSystem[] weapons)
    {
        if (weapons == null || weapons.Length == 0)
        {
            Debug.LogWarning("SetupAllWeapon called with null or empty weapons array");
            return;
        }

        for (int i = 0; i < weapons.Length; ++i)
        {
            if (weapons[i] != null)
            {
                weapons[i].ammoEvent.AddListener(UpdateAmmoHUD);
                weapons[i].grenadeAmmoEvent.AddListener(UpdateGrenadeAmmoHUD);
            }
        }
    }
    
    public void SetupEnemyCount()
    {
        if (manageGame != null)
        {
            manageGame.enemyCountEvent.AddListener(UpdateEnemyCountHUD);
        }
    }

    public void SwitchingWeapon(WeaponSystem newWeapon)
    {
        if (newWeapon == null)
        {
            Debug.LogWarning("Trying to switch to a null weapon");
            return;
        }
        
        // 이전 무기의 리스너 제거 (현재 무기가 있는 경우)
        if (weapon != null)
        {
            weapon.ammoEvent.RemoveListener(UpdateAmmoHUD);
            weapon.grenadeAmmoEvent.RemoveListener(UpdateGrenadeAmmoHUD);
        }
        
        weapon = newWeapon;
        
        // 새 무기에 리스너 등록
        weapon.ammoEvent.AddListener(UpdateAmmoHUD);
        weapon.grenadeAmmoEvent.AddListener(UpdateGrenadeAmmoHUD);

        SetupWeapon();
    }
    
    private void SetupWeapon()
    {
        if (weapon == null || textWeaponName == null || imageWeaponIcon == null)
        {
            return;
        }
        
        textWeaponName.text = weapon.WeaponName.ToString();
        
        int weaponIndex = (int)weapon.WeaponName;
        if (spriteWeaponIcons != null && weaponIndex >= 0 && weaponIndex < spriteWeaponIcons.Length)
        {
            imageWeaponIcon.sprite = spriteWeaponIcons[weaponIndex];
        }
        
        if (weaponSizeIcons != null && weaponIndex >= 0 && weaponIndex < weaponSizeIcons.Length)
        {
            imageWeaponIcon.rectTransform.sizeDelta = weaponSizeIcons[weaponIndex];
        }
    }

    private void UpdateAmmoHUD(int currentAmmo, int currentMaxAmmo)
    {
        if (textAmmo == null) return;
        
        textAmmo.text = $"<size=40>{currentAmmo}/</size=30>{currentMaxAmmo}";
        if (currentAmmo < 10)
        {
            textAmmo.text = $"<size=40> <color=#ff0000>{currentAmmo}<color=#000000ff>/</size=30>{currentMaxAmmo}";
        }
    }

    private void UpdateGrenadeAmmoHUD(int grenadeAmmo)
    {
        if (textGrenadeAmmo == null) return;
        
        textGrenadeAmmo.text = $"<size=30>{grenadeAmmo}";
    }

    private void UpdateEnemyCountHUD(int enemies)
    {
        if (textEnemyCount == null) return;
        
        textEnemyCount.text = $"Left: {enemies}";
    }

    private void UpdateHpHUD(int previous, int current)
    {      
        if (textHP == null) return;
        
        if(current <= 30)
        {
            textHP.text = $"HP <color=#ff0000>{current}";
        }
        else
        {
            textHP.text = "HP" + current;
        }

        if (previous <= current)
        {
            /*StopCoroutine("OnHealScreen");
            StartCoroutine("OnHealScreen");*/
            return;
        }

        if (previous - current > 0)
        {
            StopCoroutine("OnBloodScreen");
            StartCoroutine("OnBloodScreen");
        }
    }

    /*private IEnumerator OnHealScreen()
    {
        float percent = 0;

        while (percent < 1)
        {
            percent += Time.deltaTime;

            Color color = Color.green;
            color.a = Mathf.Lerp(1, 0, curveBloodScreen.Evaluate(percent));
            imageBloodScreen.color = color;

            yield return null;
        }
    }*/

    private IEnumerator OnBloodScreen()
    {
        if (imageBloodScreen == null || curveBloodScreen == null) yield break;
        
        float percent = 0;

        while (percent < 1)
        {
            percent += Time.deltaTime;

            Color color = imageBloodScreen.color;
            color.a = Mathf.Lerp(0.2f, 0, curveBloodScreen.Evaluate(percent));
            imageBloodScreen.color = color;

            yield return null;
        }
    }
}