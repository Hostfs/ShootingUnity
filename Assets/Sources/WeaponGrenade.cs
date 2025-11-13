using System.Collections;
using UnityEngine;

namespace Sources
{
    public class WeaponGrenade : WeaponSystem
    {
        [Header("Grenade Settings")]
        [SerializeField] private int maxGrenadeCount = 3;
        [SerializeField] private float throwCooldown = 1.5f;

        [Header("Spawn Points")]
        [SerializeField] private Transform grenadeSpawnPoint;

        [Header("Grenade Prefab")]
        [SerializeField] private Transform grenadePrefab;

        [Header("AudioClip")]
        [SerializeField] private AudioClip audioClipTakeOutWeapon;
        [SerializeField] private AudioClip audioClipThrow;

        private bool isThrowing; // 불필요한 초기화 제거
        private ThrowGrenade throwGrenadeComponent;
        private PlayerController playerController;

        private void Awake()
        {
            Setup(); // 불필요한 base 한정자 제거
            throwGrenadeComponent = GetComponentInChildren<ThrowGrenade>();
            playerController = GetComponentInParent<PlayerController>();
            weaponStatus.currentAmmo = maxGrenadeCount;
            weaponStatus.maxAmmo = maxGrenadeCount;
        }

        private void OnEnable()
        {
            PlaySound(audioClipTakeOutWeapon);
            isAttack = false;
            isThrowing = false;
        
            // 수류탄 정보 UI 갱신
            ammoEvent.Invoke(weaponStatus.currentAmmo, weaponStatus.maxAmmo);
            
            // null 체크를 삼항 연산자로 대체
            if (playerController != null)
            {
                grenadeAmmoEvent.Invoke(playerController.grenadeAmmo);
            }
        }

        public override void StartWeaponAction(int type = 0)
        {
            // 조건 검사를 한 줄로 통합
            if (isThrowing || weaponStatus.currentAmmo <= 0) return;
            
            StartCoroutine(ThrowGrenade());
        }
    
        public override void StopWeaponAction(int type = 0)
        {
            // 수류탄은 던지는 동작을 중지할 수 없음
        }
    
        private IEnumerator ThrowGrenade()
        {
            isThrowing = true;
        
            // 수류탄 개수 감소
            weaponStatus.currentAmmo--;
            ammoEvent.Invoke(weaponStatus.currentAmmo, weaponStatus.maxAmmo);
        
            // 애니메이션 실행
            animatorController.Play("Fire", -1, 0);
        
            // 효과음 재생
            PlaySound(audioClipThrow);
        
            // 수류탄 생성 로직을 조건부 삼항 연산자 대신 if-else로 유지
            // 삼항 연산자는 간단한 값 할당에 더 적합함
            if (throwGrenadeComponent != null)
            {
                throwGrenadeComponent.SetUp();
            }
            else
            {
                yield return new WaitForSeconds(0.5f);
                Instantiate(grenadePrefab, grenadeSpawnPoint.position, Quaternion.identity);
            }
        
            // 애니메이션이 끝날 때까지 대기
            yield return new WaitForSeconds(throwCooldown);
        
            // 던지기 동작 완료
            isThrowing = false;
        }
    
        public override void StartReload() { } // 빈 메서드 최소화

        public override void IncreaseMainAmmo(int ammoAmount)
        {
            // Min 함수를 사용하여 최대값 제한
            weaponStatus.currentAmmo = Mathf.Min(weaponStatus.currentAmmo + ammoAmount, maxGrenadeCount);
            ammoEvent.Invoke(weaponStatus.currentAmmo, weaponStatus.maxAmmo);
        }

        public override void IncreaseSubAmmo(int ammoAmount) { } // 빈 메서드 최소화
    
        public override void StartKnifeAction(int type = 0) { } // 빈 메서드 최소화
    
        public override void StartGrenadeAction(int type = 0) => StartWeaponAction(type); // 람다식으로 간결하게 표현
    }
}