using System.Collections;
using System.Collections.Generic;
using Sources;
using UnityEngine;

public class WeaponPistol : WeaponSystem
{
    [Header("Fire Effect")]
    [SerializeField]
    private GameObject muzzleFlash;

    [Header("Spawn Points")]
    [SerializeField]
    private Transform casingSpawnPoint;
    [SerializeField]
    private Transform bulletSpawnPoint;

    [Header("AudioClip")]
    [SerializeField]
    private AudioClip audioClipTakeOutWeapon;
    [SerializeField]
    private AudioClip audioClipFire;
    [SerializeField]
    private AudioClip[] audioClipReload;
    [SerializeField]
    private AudioClip audioClipAim;

    public bool isModChange = false;
    private CasingMemoryPool casingMemoryPool;
    private ImpactMemoryPool impactMemoryPool;
    private PlayerMovement playerMovement;
    private ThrowGrenade throwGrenade;
    private RotateToMouse rotateToMouse;
    private PlayerController playerController;

    [SerializeField]
    private WeaponKnifeCollider weaponKnifeCollider;

    private void Awake()
    {
        base.Setup();
        
        // 필수 컴포넌트들 자동 할당
        SetupComponents();
        
        // Spawn Point들이 없으면 자동 생성
        SetupSpawnPoints();
        
        weaponStatus.currentAmmo = weaponStatus.maxAmmo;
    }

// SetupComponents() 메서드에 추가 검증 로직
    private void SetupComponents()
    {
        casingMemoryPool = GetComponent<CasingMemoryPool>();
        impactMemoryPool = GetComponent<ImpactMemoryPool>();
        playerMovement = GetComponentInParent<PlayerMovement>();
        throwGrenade = GetComponentInChildren<ThrowGrenade>();
        rotateToMouse = GetComponentInParent<RotateToMouse>();
        playerController = GetComponentInParent<PlayerController>();
        mainCamera = Camera.main;

        // 필수 컴포넌트 검증
        if (impactMemoryPool == null)
        {
            Debug.LogError($"WeaponPistol ({gameObject.name}): ImpactMemoryPool 컴포넌트를 찾을 수 없습니다!");
        }
    
        if (casingMemoryPool == null)
        {
            Debug.LogWarning($"WeaponPistol ({gameObject.name}): CasingMemoryPool 컴포넌트를 찾을 수 없습니다!");
        }
    
        if (mainCamera == null)
        {
            Debug.LogError($"WeaponPistol ({gameObject.name}): Main Camera를 찾을 수 없습니다!");
        }
    }

    private void SetupSpawnPoints()
    {
        // CasingSpawnPoint가 없으면 자동 생성
        if (casingSpawnPoint == null)
        {
            GameObject casingPoint = new GameObject("CasingSpawnPoint");
            casingPoint.transform.SetParent(transform);
            casingPoint.transform.localPosition = new Vector3(0.5f, 0.2f, 0f); // 총의 우측 상단
            casingSpawnPoint = casingPoint.transform;
            Debug.LogWarning($"CasingSpawnPoint가 자동 생성되었습니다: {gameObject.name}");
        }

        // BulletSpawnPoint가 없으면 자동 생성
        if (bulletSpawnPoint == null)
        {
            GameObject bulletPoint = new GameObject("BulletSpawnPoint");
            bulletPoint.transform.SetParent(transform);
            bulletPoint.transform.localPosition = new Vector3(0f, 0f, 1f); // 총구 앞쪽
            bulletSpawnPoint = bulletPoint.transform;
            Debug.LogWarning($"BulletSpawnPoint가 자동 생성되었습니다: {gameObject.name}");
        }

        // MuzzleFlash가 없으면 기본 이펙트 생성
        if (muzzleFlash == null)
        {
            GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Quad);
            flash.name = "MuzzleFlash";
            flash.transform.SetParent(bulletSpawnPoint);
            flash.transform.localPosition = Vector3.zero;
            flash.transform.localScale = Vector3.one * 0.1f;
            flash.SetActive(false);
            muzzleFlash = flash;
            
            // 기본 머티리얼 설정 (선택사항)
            var renderer = flash.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.material.color = Color.yellow;
            }
            
            Debug.LogWarning($"MuzzleFlash가 자동 생성되었습니다: {gameObject.name}");
        }
    }

    private void OnEnable()
    {
        // AudioClip 안전장치
        if (audioClipTakeOutWeapon != null)
            PlaySound(audioClipTakeOutWeapon);
            
        if (muzzleFlash != null)
            muzzleFlash.SetActive(false);
            
        Camera.main.fieldOfView = defaultFOV;
        ammoEvent.Invoke(weaponStatus.currentAmmo, weaponStatus.maxCurrentAmmo);
        grenadeAmmoEvent.Invoke(playerController.grenadeAmmo);
        ResetVariables();
        
        // 크로스헤어 항상 활성화
        if (crossHairImage != null)
            crossHairImage.enabled = true;
    }

    private void ResetVariables()
    {
        isModChange = false;
        isAttack = false;
        isReload = false;
        isKnifeAttack = false;
        isGrenadeThrow = false;
        isWeaponReady = true;
    }

    public override void StartGrenadeAction(int type = 0)
    {
        if (!IsWeaponAvailable()) return;
        if (playerController.grenadeAmmo <= 0) return;
        StartCoroutine(OnGrenadeThrow(type));
    }

    private IEnumerator OnGrenadeThrow(int type)
    {
        isGrenadeThrow = true;
        playerController.grenadeAmmo--;
        grenadeAmmoEvent.Invoke(playerController.grenadeAmmo);
        animatorController.Play("PistolGrenadeThrow", -1, 0);
        throwGrenade.SetUp();
        yield return new WaitForEndOfFrame();

        while (true)
        {
            if (animatorController.CurrentAnimationIs("Movement"))
            {
                isGrenadeThrow = false;
                yield break;
            }
            yield return null;
        }
    }

    public override void StartKnifeAction(int type = 0)
    {
        if (!IsWeaponAvailable()) return;
        StartCoroutine(OnKnifeAttack(type));
    }

    private IEnumerator OnKnifeAttack(int type)
    {
        isKnifeAttack = true;
        weaponKnifeCollider.weapons = 1;
        StartWeaponKnifeCollider();

        animatorController.SetFloat("attackType", type);
        animatorController.Play("PistolKnife", -1, 0);

        yield return new WaitForEndOfFrame();

        while (true)
        {
            if (animatorController.CurrentAnimationIs("Movement"))
            {
                isKnifeAttack = false;
                yield break;
            }
            yield return null;
        }
    }
    
    public override void StartWeaponAction(int type = 0)
    {
        if (!IsWeaponAvailable()) return;
        if (isModChange) return;

        if (type == 0)
        {
            OnAttack();
        }
        else if (type == 1)
        {
            if (isAttack) return;
            if (playerMovement.MoveSpeed >= 5.0f) return;
            StartCoroutine("AimModeChange");
        }
    }

    public override void StopWeaponAction(int type = 0)
    {
        if (type == 0)
        {
            isAttack = false;
        }
    }

    private IEnumerator AimModeChange()
    {
        float current = 0;
        float percent = 0;
        float time = 0.1f;
        
        isModChange = true;

        animatorController.AimModeIs = !animatorController.AimModeIs;

        // 조준 모드일 때만 크로스헤어 비활성화, 해제 시 무조건 활성화
        if (animatorController.AimModeIs)
        {
            if (crossHairImage != null)
                crossHairImage.enabled = false;
        }
        else
        {
            if (crossHairImage != null)
                crossHairImage.enabled = true;
        }

        float start = mainCamera.fieldOfView;
        float end = animatorController.AimModeIs ? aimFOV : defaultFOV;

        if (end == aimFOV)
        {
            rotateToMouse.rotCamXAxisSpeed = 1.5f;
            rotateToMouse.rotCamYAxisSpeed = 0.75f;
        }
        else if (end == defaultFOV)
        {
            rotateToMouse.rotCamXAxisSpeed = 4;
            rotateToMouse.rotCamYAxisSpeed = 2;
        }

        while (percent < 1)
        {
            current += Time.deltaTime;
            percent = current / time;

            mainCamera.fieldOfView = Mathf.Lerp(start, end, percent);
            yield return null;
        }
        isModChange = false;
    }

    public override void StartReload()
    {
        if (isReload || weaponStatus.currentAmmo >= weaponStatus.maxAmmo || weaponStatus.maxCurrentAmmo <= 0) return;
        
        isModChange = false;
        StopWeaponAction();
        
        if (animatorController.AimModeIs)
        {
            mainCamera.fieldOfView = defaultFOV;
            rotateToMouse.rotCamXAxisSpeed = 4;
            rotateToMouse.rotCamYAxisSpeed = 2;
            animatorController.AimModeIs = false;
            if (crossHairImage != null)
                crossHairImage.enabled = true;
        }
        
        StartCoroutine("OnReload");
        StartCoroutine("ReloadMode", weaponStatus.currentAmmo);
    }

    private IEnumerator ReloadMode(int ammo)
    {
        if (ammo <= 0)
        {
            animatorController.ReloadType = 0;
            animatorController.OnReload();
            animatorController.Play("Reload", -1, 0);
            
            // AudioClip 안전장치
            if (audioClipReload != null && audioClipReload.Length > 0 && audioClipReload[0] != null)
                PlaySound(audioClipReload[0]);
        }
        else if (ammo > 0)
        {
            animatorController.ReloadType = 1;
            animatorController.OnReload();
            animatorController.Play("Reload", -1, 0);
            
            // AudioClip 안전장치
            if (audioClipReload != null && audioClipReload.Length > 1 && audioClipReload[1] != null)
                PlaySound(audioClipReload[1]);
        }
        yield return null;
    }

    private IEnumerator OnReload()
    {
        isReload = true;
        
        if (weaponStatus.currentAmmo == 20 && weaponStatus.firedAmmo == 0)
        {
            weaponStatus.firedAmmo = 1;
        }

        while (true)
        {
            if (!audioSource.isPlaying && animatorController.CurrentAnimationIs("Movement"))
            {
                isReload = false;
                if (weaponStatus.maxCurrentAmmo + weaponStatus.currentAmmo < weaponStatus.maxAmmo)
                {
                    weaponStatus.maxAmmo = weaponStatus.maxCurrentAmmo;
                    weaponStatus.currentAmmo += weaponStatus.maxAmmo;
                }
                else
                {
                    if (weaponStatus.currentAmmo > 0) weaponStatus.currentAmmo = weaponStatus.maxAmmo;
                    else if (weaponStatus.currentAmmo <= 0)
                    {
                        weaponStatus.currentAmmo = weaponStatus.maxAmmo - 1;
                        weaponStatus.firedAmmo--;
                    }
                }
                weaponStatus.maxCurrentAmmo -= weaponStatus.firedAmmo;
                if (weaponStatus.maxCurrentAmmo < 0) weaponStatus.maxCurrentAmmo = 0;
                ammoEvent.Invoke(weaponStatus.currentAmmo, weaponStatus.maxCurrentAmmo);
                weaponStatus.firedAmmo = 0;
                weaponStatus.maxAmmo = 21;
                yield break;
            }
            yield return null;
        }
    }

    public void OnAttack()
    {
        isAttack = true;
        if (Time.time - lastAttackTime > weaponStatus.attackRate)
        {
            if (animatorController.MoveSpeed > 0.5f)
            {
                return;
            }

            lastAttackTime = Time.time;

            if (weaponStatus.currentAmmo <= 0)
            {
                // 탄약이 없으면 자동 재장전 체크
                CheckAndReloadAmmo();
                return;
            }
            
            weaponStatus.currentAmmo--;
            weaponStatus.firedAmmo++;
            ammoEvent.Invoke(weaponStatus.currentAmmo, weaponStatus.maxCurrentAmmo);
            string animation = animatorController.AimModeIs ? "AimFire" : "Fire";
            animatorController.Play(animation, -1, 0);

            StartCoroutine("OnMuzzleFlash");
            
            // AudioClip 안전장치
            if (audioClipFire != null)
                PlaySound(audioClipFire);

            if (!isCrouch)
            {
                rotateToMouse.eulerAngleX -= 1.0f;
                rotateToMouse.eulerAngleY += 0.2f;
            }
            else
            {
                rotateToMouse.eulerAngleX -= 0.5f;
                rotateToMouse.eulerAngleY += 0.1f;
            }

            // 탄피 생성 - null 체크 추가
            if (casingMemoryPool != null && casingSpawnPoint != null)
            {
                casingMemoryPool.SpawnCasing(casingSpawnPoint.position, transform.right);
            }
            else
            {
                Debug.LogWarning("CasingMemoryPool 또는 CasingSpawnPoint가 없습니다!");
            }
            
            TwoStepRayCast();
            
            // 발사 후 탄약이 0이 되면 자동 재장전 체크
            if (weaponStatus.currentAmmo <= 0)
            {
                CheckAndReloadAmmo();
            }
        }
    }

// WeaponPistol.cs의 TwoStepRayCast() 메서드 수정 버전

private void TwoStepRayCast()
{
    Ray ray;
    RaycastHit hit;
    Vector3 targetPoint = Vector3.zero;

    // 메인 카메라 null 체크
    if (mainCamera == null)
    {
        Debug.LogError("WeaponPistol: mainCamera가 null입니다!");
        return;
    }

    ray = mainCamera.ViewportPointToRay(Vector2.one * 0.5f);

    if (Physics.Raycast(ray, out hit, weaponStatus.attackDistance))
    {
        targetPoint = hit.point;
    }
    else
    {
        targetPoint = ray.origin + ray.direction * weaponStatus.attackDistance;
    }

    // BulletSpawnPoint null 체크
    Vector3 shootOrigin = bulletSpawnPoint != null ? bulletSpawnPoint.position : transform.position;
    Vector3 attackDirection = (targetPoint - shootOrigin).normalized;
    
    if (Physics.Raycast(shootOrigin, attackDirection, out hit, weaponStatus.attackDistance))
    {
        // ImpactMemoryPool null 체크 및 안전한 호출
        if (impactMemoryPool != null)
        {
            try
            {
                impactMemoryPool.SpawnImpact(hit);
            }
            catch (System.Exception e)
            {
                Debug.LogError($"WeaponPistol: ImpactMemoryPool.SpawnImpact 호출 중 오류 발생: {e.Message}");
            }
        }
        else
        {
            Debug.LogWarning("WeaponPistol: impactMemoryPool이 null입니다!");
        }

        if (hit.collider.CompareTag("Enemy"))
        {
            // EnemyFSM가 null이 아니면 데미지 처리
            var enemy = hit.transform.GetComponent<EnemyFSM>();
            if (enemy != null)
            {
                hit.rigidbody?.AddForceAtPosition(new Vector3(10f, 0, 0), hit.transform.position);
                enemy.TakeDamage(weaponStatus.damage);
            }
        }
        else if (hit.transform.CompareTag("ExplosiveObject"))
        {
            var explosive = hit.transform.GetComponent<ExplosiveObject>();
            if (explosive != null)
                explosive.TakeDamage(weaponStatus.damage);
        }
        else if (hit.collider.CompareTag("EnemyHead"))
        {
            var enemy = hit.transform.GetComponent<EnemyFSM>();
            if (enemy != null)
            {
                enemy.TakeDamage(weaponStatus.damage + 100);
            }
        }
    }
}


    private IEnumerator OnMuzzleFlash()
    {
        if (muzzleFlash != null)
        {
            muzzleFlash.SetActive(true);
            yield return new WaitForSeconds(weaponStatus.attackRate * 0.3f);
            muzzleFlash.SetActive(false);
        }
    }

    public override void IncreaseMainAmmo(int ammoAmount)
    {
        weaponStatus.maxCurrentAmmo += ammoAmount;
        ammoEvent.Invoke(weaponStatus.currentAmmo, weaponStatus.maxCurrentAmmo);
    }

    public override void IncreaseSubAmmo(int ammoAmount) { }

    public void StartWeaponKnifeCollider()
    {
        if (weaponKnifeCollider != null)
        {
            weaponKnifeCollider.StartCollider(weaponStatus.knifeDamage);
        }
    }
}