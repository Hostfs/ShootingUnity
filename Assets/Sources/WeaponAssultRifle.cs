using System.Collections;
using System.Collections.Generic;
using Sources;
using UnityEngine;

public class WeaponAssultRifle : WeaponSystem
{
    [Header("Fire Effect")]
    [SerializeField]
    private GameObject muzzleFlash;

    [Header("Spawn Points")]
    [SerializeField]
    private Transform casingSpawnPoint;
    [SerializeField]
    private Transform bulletSpawnPoint;

    [Header("Holographic Sight")]
    [SerializeField]
    private GameObject holographicSight; // 홀로그램 사이트 UI
    [SerializeField]
    private Vector2 holographicSightOffset = new Vector2(0, 50f); // 크로스헤어 대비 오프셋

    [Header("AudioClip")]
    [SerializeField]
    private AudioClip audioClipTakeOutWeapon;
    [SerializeField]
    private AudioClip audioClipFire;
    [SerializeField]
    private AudioClip[] audioClipReload;
    [SerializeField]
    private AudioClip audioClipAim;
    [SerializeField]
    private AudioClip audioClipKnife;

    [SerializeField]
    private WeaponKnifeCollider weaponKnifeCollider;

    public bool isModChange = false;

    private CasingMemoryPool casingMemoryPool;
    private ImpactMemoryPool impactMemoryPool;
    private PlayerMovement playerMovement;
    private ThrowGrenade throwGrenade;
    private RotateToMouse rotateToMouse;
    private PlayerController playerController;

    public int cnt = 0;

    private void Awake()
    {
        base.Setup();

        casingMemoryPool = GetComponent<CasingMemoryPool>();
        impactMemoryPool = GetComponent<ImpactMemoryPool>();
        playerMovement = GetComponentInParent<PlayerMovement>();
        throwGrenade = GetComponentInChildren<ThrowGrenade>();
        rotateToMouse = GetComponentInParent<RotateToMouse>();
        playerController = GetComponentInParent<PlayerController>();
        mainCamera = Camera.main;
        weaponStatus.currentAmmo = weaponStatus.maxAmmo;

        // 홀로그램 사이트 초기화
        if (holographicSight != null)
        {
            holographicSight.SetActive(false);
        }
    }

    private void OnEnable()
    {
        PlaySound(audioClipTakeOutWeapon);
        muzzleFlash.SetActive(false);
        Camera.main.fieldOfView = defaultFOV;
        ammoEvent.Invoke(weaponStatus.currentAmmo, weaponStatus.maxCurrentAmmo);
        grenadeAmmoEvent.Invoke(playerController.grenadeAmmo);
        ResetVariables();
    }

    private void ResetVariables()
    {
        isModChange = false;
        isAttack = false;
        isKnifeAttack = false;
        isReload = false;
        isGrenadeThrow = false;
        isWeaponReady = true;
        
        // 홀로그램 사이트 비활성화 (크로스헤어는 항상 활성화 유지)
        if (holographicSight != null)
        {
            holographicSight.SetActive(false);
        }
        
        // 크로스헤어 항상 활성화
        if (crossHairImage != null)
        {
            crossHairImage.enabled = true;
        }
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
        animatorController.Play("Throw", -1, 0);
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
        weaponKnifeCollider.weapons = 0;
        StartWeaponKnifeCollider();

        animatorController.SetFloat("attackType", type);
        animatorController.Play("Knife", -1, 0);
        PlaySound(audioClipKnife);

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
        
        // 게임 오브젝트가 비활성화 상태면 코루틴을 시작하지 않음
        if (!gameObject.activeInHierarchy) return;

        if (type == 0)
        {
            if (weaponStatus.isAutomaticAttack)
            {
                StopCoroutine("OnAttackLoop");
                StartCoroutine("OnAttackLoop");
            }
            else
            {
                OnAttack();
            }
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
            cnt = 0;
            isAttack = false;
            StopCoroutine("OnAttackLoop");
        }
    }

    private IEnumerator AimModeChange()
    {
        float current = 0;
        float percent = 0;
        float time = 0.3f;

        isModChange = true;

        animatorController.AimModeIs = !animatorController.AimModeIs;

        float start = mainCamera.fieldOfView;
        float end = animatorController.AimModeIs ? aimFOV : defaultFOV;

        // 조준 모드에 따라 UI 전환 (크로스헤어는 항상 유지)
        if (animatorController.AimModeIs)
        {
            // 조준 모드: 홀로그램 사이트 활성화, 크로스헤어는 유지
            if (holographicSight != null)
            {
                holographicSight.SetActive(true);
                SetHolographicSightPosition();
            }
            rotateToMouse.rotCamXAxisSpeed = 1.5f;
            rotateToMouse.rotCamYAxisSpeed = 0.75f;
        }
        else
        {
            // 일반 모드: 홀로그램 사이트 비활성화, 크로스헤어는 유지
            if (holographicSight != null)
            {
                holographicSight.SetActive(false);
            }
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

    private void SetHolographicSightPosition()
    {
        if (holographicSight != null && crossHairImage != null)
        {
            RectTransform holographicRect = holographicSight.GetComponent<RectTransform>();
            RectTransform crossHairRect = crossHairImage.GetComponent<RectTransform>();
            
            if (holographicRect != null && crossHairRect != null)
            {
                // 크로스헤어 위치를 기준으로 오프셋 적용
                Vector2 crossHairPos = crossHairRect.anchoredPosition;
                holographicRect.anchoredPosition = crossHairPos + holographicSightOffset;
            }
        }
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
            
            // 재장전 시 홀로그램 사이트만 비활성화, 크로스헤어는 유지
            if (holographicSight != null)
            {
                holographicSight.SetActive(false);
            }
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
            PlaySound(audioClipReload[0]);
        }
        else if (ammo > 0)
        {
            animatorController.ReloadType = 1;
            animatorController.OnReload();
            animatorController.Play("Reload", -1, 0);
            PlaySound(audioClipReload[1]);
        }
        yield return null;
    }

    private IEnumerator OnReload()
    {
        isReload = true;
        if (weaponStatus.currentAmmo == 30 && weaponStatus.firedAmmo == 0)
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
                weaponStatus.maxAmmo = 31;
                yield break;
            }
            yield return null;
        }
    }

    private IEnumerator OnAttackLoop()
    {
        while (true)
        {
            OnAttack();
            
            // 공격 후 탄약이 없고 재장전이 시작되었으면 코루틴 중단
            if (weaponStatus.currentAmmo <= 0 && isReload)
            {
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
            PlaySound(audioClipFire);

            cnt++;
            if (!isCrouch)
            {
                if (cnt < 8)
                {
                    rotateToMouse.eulerAngleX -= Random.Range(1.0f, 1.5f);
                }
                if (cnt >= 8 && cnt < 16)
                {
                    rotateToMouse.eulerAngleX -= Random.Range(0.3f, 0.8f);
                    rotateToMouse.eulerAngleY += 1f;
                }
                else if (cnt >= 16)
                {
                    rotateToMouse.eulerAngleX -= Random.Range(0.3f, 0.8f);
                    rotateToMouse.eulerAngleY -= 0.5f;
                }
            }
            else if(isCrouch)
            {
                if (cnt < 8)
                {
                    rotateToMouse.eulerAngleX -= Random.Range(0.5f, 0.75f);
                }
                if (cnt >= 8 && cnt < 16)
                {
                    rotateToMouse.eulerAngleX -= Random.Range(0.15f, 0.4f);
                    rotateToMouse.eulerAngleY += 0.5f;
                }
                else if (cnt >= 16)
                {
                    rotateToMouse.eulerAngleX -= Random.Range(0.15f, 0.4f);
                    rotateToMouse.eulerAngleY -= 0.25f;
                }
            }

            casingMemoryPool.SpawnCasing(casingSpawnPoint.position, transform.right);
            TwoStepRayCast();
            
            // 발사 후 탄약이 0이 되면 자동 재장전 체크
            if (weaponStatus.currentAmmo <= 0)
            {
                CheckAndReloadAmmo();
            }
        }
    }

    private void TwoStepRayCast()
    {
        Ray ray;
        RaycastHit hit;
        Vector3 targetPoint = Vector3.zero;

        // 조준 모드 여부와 관계없이 화면 중앙을 기준으로 레이캐스트
        Vector2 aimPoint = Vector2.one * 0.5f; // 화면 중앙
        
        ray = mainCamera.ViewportPointToRay(aimPoint);

        if (Physics.Raycast(ray, out hit, weaponStatus.attackDistance))
        {
            targetPoint = hit.point;
        }
        else
        {
            targetPoint = ray.origin + ray.direction * weaponStatus.attackDistance;
        }

        Vector3 attackDirection = (targetPoint - bulletSpawnPoint.position).normalized;
        if (Physics.Raycast(bulletSpawnPoint.position, attackDirection, out hit, weaponStatus.attackDistance))
        {
            impactMemoryPool.SpawnImpact(hit);

            if (hit.collider.CompareTag("Enemy"))
            {
                hit.rigidbody.AddForceAtPosition(new Vector3(10f, 0, 0), hit.transform.position);
                hit.transform.GetComponent<EnemyFSM>().TakeDamage(weaponStatus.damage);
            }
            else if (hit.transform.CompareTag("ExplosiveObject"))
            {
                hit.transform.GetComponent<ExplosiveObject>().TakeDamage(weaponStatus.damage);
            }
            else if (hit.collider.CompareTag("EnemyHead"))
            {
                hit.transform.GetComponent<EnemyFSM>().TakeDamage(weaponStatus.damage + 100);
            }
        }
    }

    private IEnumerator OnMuzzleFlash()
    {
        muzzleFlash.SetActive(true);
        yield return new WaitForSeconds(weaponStatus.attackRate * 0.3f);
        muzzleFlash.SetActive(false);
    }

    public override void IncreaseMainAmmo(int ammoAmount)
    {
        weaponStatus.maxCurrentAmmo += ammoAmount;
        playerController.grenadeAmmo += 2;
        ammoEvent.Invoke(weaponStatus.currentAmmo, weaponStatus.maxCurrentAmmo);
        grenadeAmmoEvent.Invoke(playerController.grenadeAmmo);
    }

    public override void IncreaseSubAmmo(int ammoAmount) { }

    public void StartWeaponKnifeCollider()
    {
        weaponKnifeCollider.StartCollider(weaponStatus.knifeDamage);
    }
}