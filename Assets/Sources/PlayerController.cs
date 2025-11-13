using System.Collections;
using UnityEngine;

    public class PlayerController : MonoBehaviour
    {
        // 키 설정을 const로 변경하여 성능 향상
        private const KeyCode KeyCodeRun = KeyCode.LeftShift;
        private const KeyCode KeyCodeJump = KeyCode.Space;
        private const KeyCode KeyCodeReload = KeyCode.R;
        private const KeyCode KeyCodeKnife = KeyCode.V;
        private const KeyCode KeyCodeGrenade = KeyCode.G;
        private const KeyCode KeyCodeCrouch = KeyCode.LeftControl;
        private const KeyCode KeyCodeLeanLeft = KeyCode.Q;
        private const KeyCode KeyCodeLeanRight = KeyCode.E;

        [Header("Audio Clips")]
        [SerializeField] private AudioClip audioClipWalk;
        [SerializeField] private AudioClip audioClipRun;

        // 캐싱된 컴포넌트 참조
        private PlayerMovement playerMovement;
        private RotateToMouse rotateToMouse;
        private PlayerStatus playerStatus;
        private AudioSource audioSource;
        private WeaponSystem weapon;
        public GameObject gameOverMenu;

        private float speed = 0.1f;
        public int grenadeAmmo = 3;

        // 이전 상태 캐싱
        private bool wasCrouching;
    
#pragma warning disable 0414
        private bool wasLeaningLeft;
        private bool wasLeaningRight;
#pragma warning restore 0414

        [Header("Leaning Objects")]
        [SerializeField] private Transform playerCamera;
        [SerializeField] private Transform LeanLeft;
        [SerializeField] private Transform LeanRight;
        [SerializeField] private Transform idle;
        [SerializeField] private Transform HitLeft;
        [SerializeField] private Transform HitRight;

        // 자주 사용되는 Vector3 값 캐싱
        private readonly Vector3 halfScale = new Vector3(0.5f, 0.5f, 0.5f);
        private readonly Vector3 fullScale = Vector3.one;

        private void Awake()
        {
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.Locked;
        
            // 컴포넌트 캐싱
            rotateToMouse = GetComponent<RotateToMouse>();
            playerMovement = GetComponent<PlayerMovement>();
            playerStatus = GetComponent<PlayerStatus>();
            audioSource = GetComponent<AudioSource>();
        }

        private void Update()
        {
            // 시간이 멈춘 상태가 아닐 때만 업데이트 실행
            if (Time.timeScale == 0f) return;
        
            UpdateRotate();
            UpdateMove();
            UpdateJump();
            UpdateWeaponAction();
        }

        public void UpdateRotate()
        {
            // 입력값 한 번만 가져오기
            float mouseX = Input.GetAxis("Mouse X");
            float mouseY = Input.GetAxis("Mouse Y");
            rotateToMouse.updateRotate(mouseX, mouseY);
        }

        private void UpdateMove()
        {
            // 수평/수직 입력값 가져오기
            float h = Input.GetAxisRaw("Horizontal");
            float v = Input.GetAxisRaw("Vertical");

            // 움직임이 있을 때만 처리
            bool isMoving = h != 0 || v != 0;
            if (isMoving)
            {
                // 달리기 상태 처리
                bool isRun = v > 0 && playerMovement.MoveSpeed > 1.5f && Input.GetKey(KeyCodeRun);
            
                // 조준 모드에서 달리기 시작할 때 조준 해제
                if (isRun && weapon.AnimatorController.AimModeIs)
                {
                    rotateToMouse.rotCamXAxisSpeed = 4;
                    rotateToMouse.rotCamYAxisSpeed = 2;
                    weapon.AnimatorController.AimModeIs = false;
                    weapon.mainCamera.fieldOfView = weapon.defaultFOV;
                    weapon.crossHairImage.enabled = !weapon.crossHairImage.enabled;
                }

                // 특수 이동 속도 조정 - 삼항연산자로 간결하게
                bool isLookingUpDown = h == 0 && ((rotateToMouse.eulerAngleX >= 75 && rotateToMouse.eulerAngleX <= 85) ||
                                                  (rotateToMouse.eulerAngleX >= -85 && rotateToMouse.eulerAngleX <= -75));
            
                if (isLookingUpDown)
                {
                    playerStatus.walkSpeed = 15;
                    playerStatus.runSpeed = 30;
                }
                else if (Input.GetKey(KeyCodeCrouch))
                {
                    playerStatus.walkSpeed = 1;
                }
                else
                {
                    playerStatus.walkSpeed = 3;
                    playerStatus.runSpeed = 5;
                }

                // 이동 속도 설정
                playerMovement.MoveSpeed = isRun ? playerStatus.RunSpeed : playerStatus.WalkSpeed;

                // 애니메이션 속도 조정
                if (isRun)
                {
                    weapon.AnimatorController.MoveSpeed = Mathf.Min(
                        weapon.AnimatorController.MoveSpeed + Mathf.Lerp(0, 0.5f, 0.1f), 1);
                }
                else
                {
                    weapon.AnimatorController.MoveSpeed = 0.5f;
                }

                // 오디오 설정
                if (!audioSource.isPlaying || audioSource.clip != (isRun ? audioClipRun : audioClipWalk))
                {
                    audioSource.clip = isRun ? audioClipRun : audioClipWalk;
                    audioSource.loop = true;
                    audioSource.Play();
                }
            }
            else
            {
                // 움직이지 않을 때
                playerMovement.MoveSpeed = 0;
                weapon.AnimatorController.MoveSpeed = 0;

                if (audioSource.isPlaying)
                {
                    audioSource.Stop();
                }
            }

            // 이동 방향 설정
            playerMovement.MoveTo(new Vector3(h, 0, v));
        }

        private void UpdateJump() => playerMovement.Jump(Input.GetKeyDown(KeyCodeJump));

        private void UpdateWeaponAction()
        {
            if (weapon == null) return;

            // 무기 액션 처리 - 공격
            if (Input.GetMouseButtonDown(0))
            {
                weapon.StartWeaponAction(0);
            } else if (Input.GetMouseButtonUp(0)) {
                weapon.StopWeaponAction(0);
            }

            // 무기 액션 처리 - 조준
            if (Input.GetMouseButtonDown(1)) weapon.StartWeaponAction(1);
            else if (Input.GetMouseButtonUp(1)) weapon.StopWeaponAction(1);

            // 특수 액션 처리
            if (Input.GetKeyDown(KeyCodeReload)) weapon.StartReload();
            if (Input.GetKeyDown(KeyCodeKnife)) weapon.StartKnifeAction();
            if (Input.GetKeyDown(KeyCodeGrenade)) weapon.StartGrenadeAction();

            // 웅크리기 처리
            bool isCrouching = Input.GetKey(KeyCodeCrouch);
            if (isCrouching != wasCrouching)
            {
                wasCrouching = isCrouching;
                weapon.isCrouch = isCrouching;
            
                if (isCrouching)
                {
                    transform.localScale = Vector3.Lerp(transform.localScale, halfScale, 5f * Time.deltaTime);
                }
                else
                {
                    transform.localScale = fullScale;
                }
            }
            else if (isCrouching)
            {
                transform.localScale = Vector3.Lerp(transform.localScale, halfScale, 5f * Time.deltaTime);
            }

            // 기울이기 처리
            HandleLeaning();
        }
    
        private void HandleLeaning()
        {
            bool isLeaningLeft = Input.GetKey(KeyCodeLeanLeft);
            bool isLeaningRight = Input.GetKey(KeyCodeLeanRight);

            // 기울이기 상태에 따라 처리
            if (isLeaningLeft && !isLeaningRight)
            {
                LerpCameraTransform(LeanLeft);
                wasLeaningLeft = true;
                wasLeaningRight = false;
            }
            else if (isLeaningRight && !isLeaningLeft)
            {
                LerpCameraTransform(LeanRight);
                wasLeaningRight = true;
                wasLeaningLeft = false;
            }
            else
            {
                LerpCameraTransform(idle);
            
                // 원래 위치로 복귀 확인
                if (Vector3.Distance(playerCamera.position, idle.position) < 0.01f && 
                    Quaternion.Angle(playerCamera.rotation, idle.rotation) < 0.1f)
                {
                    wasLeaningLeft = false;
                    wasLeaningRight = false;
                }
            }
        }
    
        // 카메라 위치/회전 보간 처리를 별도 메서드로 분리
        private void LerpCameraTransform(Transform target)
        {
            playerCamera.position = Vector3.Lerp(playerCamera.position, target.position, speed);
            playerCamera.rotation = Quaternion.Lerp(playerCamera.rotation, target.rotation, speed);
        }

        private void HitByEnemy()
        {
            // 삼항 연산자로 간결하게 처리
            Transform hitDirection = Random.Range(0, 2) == 0 ? HitRight : HitLeft;
            playerCamera.rotation = Quaternion.Lerp(playerCamera.rotation, hitDirection.rotation, speed);
        }

        public void TakeDamage(int damage)
        {
            HitByEnemy();
            if (playerStatus.DecreaseHP(damage))
            {
                StartCoroutine(nameof(GameOver));
            }
        }

        private IEnumerator GameOver()
        {
            // 자식 오브젝트 비활성화
            for (int i = 0; i < 3; ++i)
            {
                transform.GetChild(0).GetChild(i).gameObject.SetActive(false);
            }

            yield return new WaitForSeconds(1);
        
            // 게임 오버 처리
            gameOverMenu.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 0;
        }
    
        // 무기 전환
        public void SwitchingWeapon(WeaponSystem newWeapon) => weapon = newWeapon;
    }