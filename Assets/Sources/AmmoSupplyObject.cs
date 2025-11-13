using System.Collections;
using System.Collections.Generic;
using Sources;
using UnityEngine;

public class AmmoSupplyObject : MonoBehaviour
{
    [SerializeField]
    private int ammoAmount = 60;
    [SerializeField]
    private int subAmmoAmount = 40;
    [SerializeField]
    private float moveDistance = 0.2f;
    [SerializeField]
    private float pingpongSpeed = 0.5f;
    [SerializeField]
    private float rotateSpeed = 50;

    private IEnumerator Start()
    {
        float y = transform.position.y;

        while (true)
        {
            transform.Rotate(Vector3.up * rotateSpeed * Time.deltaTime);

            Vector3 position = transform.position;
            position.y = Mathf.Lerp(y, y + moveDistance, Mathf.PingPong(Time.time * pingpongSpeed, 1));
            transform.position = position;

            yield return null;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            // 플레이어의 무기 시스템 직접 찾기
            WeaponSystem playerWeapon = null;
            
            // 플레이어 컨트롤러를 통해 현재 활성화된 무기 얻기
            PlayerController playerController = other.GetComponent<PlayerController>();
            if (playerController == null)
            {
                playerController = other.GetComponentInParent<PlayerController>();
            }
            
            if (playerController != null)
            {
                // 플레이어의 자식 오브젝트들 중에서 활성화된 WeaponSystem 찾기
                WeaponSystem[] weapons = playerController.GetComponentsInChildren<WeaponSystem>(true);
                foreach (var weapon in weapons)
                {
                    if (weapon.gameObject.activeInHierarchy)
                    {
                        playerWeapon = weapon;
                        break;
                    }
                }
                
                // 활성화된 무기가 있으면 탄약 증가
                if (playerWeapon != null)
                {
                    Debug.Log("Ammo supplied to player");
                    playerWeapon.IncreaseMainAmmo(ammoAmount);
                    playerWeapon.IncreaseSubAmmo(subAmmoAmount);
                    Destroy(gameObject);
                }
                else
                {
                    Debug.LogWarning("Player has no active weapon");
                }
            }
            else
            {
                Debug.LogWarning("PlayerController not found on colliding object");
            }
        }
    }
    
    // 더 이상 사용하지 않음
    public void useAmmoSupply(GameObject entity)
    {
        WeaponSystem weaponSystem = entity.GetComponent<WeaponSystem>();
        if (weaponSystem != null)
        {
            weaponSystem.IncreaseMainAmmo(ammoAmount);
            weaponSystem.IncreaseSubAmmo(subAmmoAmount);
            Destroy(gameObject);
        }
    }
}