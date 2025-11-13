using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// MonoBehaviour 상속을 제거하고 일반 클래스로 변경
public class MemoryPool
{
    // 메모리 풀로 관리되는 오브젝트 정보
    private class PoolItem
    {
        public bool isActive;     // 활성화/비활성화 정보
        public GameObject gameObject;  // 실제 게임 오브젝트
    }

    private GameObject originalPrefab;  // 복제할 원본 프리팹
    private List<PoolItem> poolItemList;  // 생성된 오브젝트 정보 리스트
    private int increaseCount = 5;  // 오브젝트가 부족할 때 추가 생성되는 개수

    // 프리팹을 인자로 받는 생성자 (이제 MonoBehaviour가 아니라 정상 작동함)
    public MemoryPool(GameObject prefab)
    {
        originalPrefab = prefab;
        poolItemList = new List<PoolItem>();

        // 처음 시작시 increaseCount만큼 오브젝트 생성
        InstantiateObjects();
    }

    // increaseCount 단위로 오브젝트를 생성
    public void InstantiateObjects()
    {
        for (int i = 0; i < increaseCount; ++i)
        {
            PoolItem poolItem = new PoolItem();

            poolItem.isActive = false;
            poolItem.gameObject = GameObject.Instantiate(originalPrefab);
            poolItem.gameObject.SetActive(false);

            poolItemList.Add(poolItem);
        }
    }

    // 사용 가능한 오브젝트를 검색해서 반환
    public GameObject ActivatePoolItem()
    {
        // 현재 생성해서 관리하는 모든 오브젝트 중에 비활성화된 오브젝트 검색
        for (int i = 0; i < poolItemList.Count; ++i)
        {
            if (poolItemList[i].isActive == false)
            {
                poolItemList[i].isActive = true;
                poolItemList[i].gameObject.SetActive(true);

                return poolItemList[i].gameObject;
            }
        }

        // 비활성화된 오브젝트가 없을 경우 추가로 오브젝트 생성
        InstantiateObjects();

        // 맨 마지막 인덱스의 오브젝트 활성화 후 반환
        int lastIndex = poolItemList.Count - 1;
        poolItemList[lastIndex].isActive = true;
        poolItemList[lastIndex].gameObject.SetActive(true);

        return poolItemList[lastIndex].gameObject;
    }

    // 현재 사용이 끝난 오브젝트를 비활성화
    public void DeactivatePoolItem(GameObject removeObject)
    {
        if (removeObject == null) return;

        for (int i = 0; i < poolItemList.Count; ++i)
        {
            if (poolItemList[i].gameObject == removeObject)
            {
                poolItemList[i].isActive = false;
                poolItemList[i].gameObject.SetActive(false);

                return;
            }
        }
    }

    // 모든 오브젝트 비활성화
    public void DeactivateAllPoolItems()
    {
        for (int i = 0; i < poolItemList.Count; ++i)
        {
            if (poolItemList[i].gameObject != null && poolItemList[i].isActive)
            {
                poolItemList[i].isActive = false;
                poolItemList[i].gameObject.SetActive(false);
            }
        }
    }
}