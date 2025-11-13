using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public enum ImpactType { Normal = 0, Enemy, }

public class ImpactMemoryPool : MonoBehaviour
{
    [SerializeField]
    private GameObject[] impactPrefab;
    private MemoryPool[] memoryPool;

    private void Awake()
    {
        InitializeMemoryPools();
    }

    private void InitializeMemoryPools()
    {
        // impactPrefab 배열 검증
        if (impactPrefab == null || impactPrefab.Length == 0)
        {
            Debug.LogError($"ImpactMemoryPool ({gameObject.name}): impactPrefab 배열이 비어있거나 null입니다!");
            return;
        }

        // 각 프리팹이 null인지 검사
        for (int i = 0; i < impactPrefab.Length; i++)
        {
            if (impactPrefab[i] == null)
            {
                Debug.LogError($"ImpactMemoryPool ({gameObject.name}): impactPrefab[{i}]이 null입니다!");
            }
        }

        // 메모리풀 초기화
        memoryPool = new MemoryPool[impactPrefab.Length];
        for (int i = 0; i < impactPrefab.Length; ++i)
        {
            if (impactPrefab[i] != null)
            {
                memoryPool[i] = new MemoryPool(impactPrefab[i]);
            }
            else
            {
                Debug.LogWarning($"ImpactMemoryPool ({gameObject.name}): impactPrefab[{i}]이 null이므로 메모리풀을 생성하지 않습니다.");
            }
        }
    }

    public void SpawnImpactKnife(Collider other, Transform knifeTransform)
    {
        if (other == null || knifeTransform == null)
        {
            Debug.LogWarning("SpawnImpactKnife: other 또는 knifeTransform이 null입니다.");
            return;
        }

        if (other.gameObject.CompareTag("Floor") || other.gameObject.CompareTag("ExplosiveObject"))
        {
            OnSpawnImpact(ImpactType.Normal, knifeTransform.position, Quaternion.Inverse(knifeTransform.rotation));
        }
        else if (other.transform.CompareTag("Enemy"))
        {
            OnSpawnImpact(ImpactType.Enemy, knifeTransform.position, Quaternion.Inverse(knifeTransform.rotation));
        }
    }

    public void SpawnImpact(RaycastHit hit)
    {
        if (hit.collider == null)
        {
            Debug.LogWarning("SpawnImpact: RaycastHit의 collider가 null입니다.");
            return;
        }

        if (hit.collider.CompareTag("Floor") || hit.transform.CompareTag("ExplosiveObject") || hit.collider.CompareTag("EnemyHead"))
        {
            OnSpawnImpact(ImpactType.Normal, hit.point, Quaternion.LookRotation(hit.normal));
        }
        else if(hit.transform.CompareTag("Enemy"))
        {
            OnSpawnImpact(ImpactType.Enemy, hit.point, Quaternion.LookRotation(hit.normal));
        }
    }

    public void OnSpawnImpact(ImpactType type, Vector3 position, Quaternion rotation)
    {
        // 메모리풀 배열이 초기화되지 않았는지 확인
        if (memoryPool == null)
        {
            Debug.LogError($"ImpactMemoryPool ({gameObject.name}): memoryPool이 초기화되지 않았습니다!");
            return;
        }

        // 타입 인덱스가 유효한 범위인지 확인
        int typeIndex = (int)type;
        if (typeIndex < 0 || typeIndex >= memoryPool.Length)
        {
            Debug.LogError($"ImpactMemoryPool ({gameObject.name}): ImpactType {type} (인덱스: {typeIndex})가 유효하지 않습니다. 배열 길이: {memoryPool.Length}");
            return;
        }

        // 해당 인덱스의 메모리풀이 null인지 확인
        if (memoryPool[typeIndex] == null)
        {
            Debug.LogError($"ImpactMemoryPool ({gameObject.name}): memoryPool[{typeIndex}]이 null입니다. ImpactType: {type}");
            return;
        }

        // 메모리풀에서 아이템 활성화
        GameObject item = memoryPool[typeIndex].ActivatePoolItem();
        if (item == null)
        {
            Debug.LogError($"ImpactMemoryPool ({gameObject.name}): ActivatePoolItem()이 null을 반환했습니다. ImpactType: {type}");
            return;
        }

        // 위치 및 회전 설정
        item.transform.position = position;
        item.transform.rotation = rotation;

        // Impact 컴포넌트 설정
        Impact impactComponent = item.GetComponent<Impact>();
        if (impactComponent != null)
        {
            impactComponent.Setup(memoryPool[typeIndex]);
        }
        else
        {
            Debug.LogWarning($"ImpactMemoryPool ({gameObject.name}): Impact 컴포넌트를 찾을 수 없습니다. GameObject: {item.name}");
        }
    }

    // 디버깅용 메서드
    [System.Diagnostics.Conditional("UNITY_EDITOR")]
    public void DebugMemoryPoolStatus()
    {
        if (memoryPool == null)
        {
            Debug.Log("MemoryPool이 null입니다.");
            return;
        }

        for (int i = 0; i < memoryPool.Length; i++)
        {
            if (memoryPool[i] == null)
            {
                Debug.Log($"MemoryPool[{i}] is null");
            }
            else
            {
                Debug.Log($"MemoryPool[{i}] is initialized");
            }
        }
    }
}