using System.Collections;
using System.Collections.Generic;
using Sources;
using UnityEngine;

public class EnemyBullet : MonoBehaviour
{
    private MovementTransform movement;
    private float bulletDistance = 30;
    private int damage = 5;

    public void SetUp(Vector3 position)
    {
        movement = GetComponent<MovementTransform>();
        StartCoroutine("OnMove", position);
    }

    private IEnumerator OnMove(Vector3 targetPosition)
    {
        Vector3 start = transform.position;

        movement.MoveTo((targetPosition - transform.position).normalized);

        while (true)
        {
            if (Vector3.Distance(transform.position, start) >= bulletDistance)
            {
                Destroy(gameObject);

                yield break;
            }
            yield return null;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if(other.CompareTag("Player"))
        {
            // PlayerController가 other에 없을 수 있으므로 안전하게 찾기
            PlayerController playerController = other.GetComponent<PlayerController>();
            
            // 현재 콜라이더에서 PlayerController를 찾지 못한 경우 부모에서 찾기 시도
            if(playerController == null)
            {
                playerController = other.GetComponentInParent<PlayerController>();
            }
            
            // PlayerController를 찾았을 경우에만 데미지 적용
            if(playerController != null)
            {
                playerController.TakeDamage(damage);
            }
            
            Destroy(gameObject);
        }
        else if(other.CompareTag("Floor") || other.CompareTag("ExplosiveObject"))
        {
            Destroy(gameObject);
        }
    }
}