using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class WeaponKnife : WeaponSystem
{
    /*[Header("AudioClip")]
    [SerializeField]
    private AudioClip audioClipTakeOutWeapon;
    [SerializeField]
    private AudioClip audioClipFire;*/

    [SerializeField]
    private WeaponKnifeCollider weaponKnifeCollider;

    private void Awake()
    {
        base.Setup();
        weaponStatus.currentAmmo = weaponStatus.maxAmmo;
    }

    private void OnEnable()
    {
        //PlaySound(audioClipTakeOutWeapon);
        isAttack = false;

        ammoEvent.Invoke(weaponStatus.currentAmmo, weaponStatus.maxAmmo);
    }

    public override void StartKnifeAction(int type = 0)
    {
        if (isAttack) return;

        StopAllCoroutines();
        StartCoroutine(weaponStatus.isAutomaticAttack ? OnAttackLoop(type) : OnAttack(type));
    }

    public override void StopWeaponAction(int type = 0)
    {
        isAttack = false;
        StopAllCoroutines();
    }

    private IEnumerator OnAttackLoop(int type)
    {
        while (true)
        {
            yield return StartCoroutine(OnAttack(type));
        }
    }

    private IEnumerator OnAttack(int type)
    {
        isAttack = true;
        animatorController.SetFloat("attackType", type);
        animatorController.Play("Fire", -1, 0);

        yield return new WaitForEndOfFrame();

        while (!animatorController.CurrentAnimationIs("Movement"))
        {
            yield return null;
        }

        isAttack = false;
        //PlaySound(audioClipFire);
    }

    public void StartWeaponKnifeCollider()
    {
        weaponKnifeCollider.StartCollider(weaponStatus.damage);
    }

    // Empty overrides - required by base class
    public override void StartWeaponAction(int type = 0) { }
    public override void StartReload() { }
    public override void StartGrenadeAction(int type = 0) { }
    public override void IncreaseMainAmmo(int ammoAmount) { }
    public override void IncreaseSubAmmo(int ammoAmount) { }
}