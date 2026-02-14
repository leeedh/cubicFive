using UnityEngine;

namespace CubicFive.Input
{
    /// <summary>
    /// 보드 중심을 기준으로 회전하는 Orbit 카메라 컨트롤러
    /// PC: 마우스 드래그로 회전, 스크롤로 줌
    /// Mobile: 한 손 드래그로 회전, 두 손 핀치로 줌
    /// </summary>
    public class CameraController : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform target; // 보드 중심
        [SerializeField] private Vector3 targetOffset = Vector3.zero;

        [Header("Rotation Settings")]
        [SerializeField] private float rotationSpeed = 5f;
        [SerializeField] private float smoothTime = 0.1f;
        [SerializeField] private float minVerticalAngle = -80f;
        [SerializeField] private float maxVerticalAngle = 80f;

        [Header("Zoom Settings")]
        [SerializeField] private float zoomSpeed = 2f;
        [SerializeField] private float minDistance = 5f;
        [SerializeField] private float maxDistance = 20f;
        [SerializeField] private float initialDistance = 10f;

        [Header("Inertia")]
        [SerializeField] private bool enableInertia = true;
        [SerializeField] private float inertiaDamping = 5f;

        // 현재 상태
        private float currentDistance;
        private float horizontalAngle = 45f;
        private float verticalAngle = 30f;

        // 목표 상태 (부드러운 이동용)
        private float targetHorizontalAngle;
        private float targetVerticalAngle;
        private float targetDistance;

        // 속도 (관성용)
        private float horizontalVelocity;
        private float verticalVelocity;
        private Vector2 rotationVelocity;

        // 입력 상태
        private bool isDragging;
        private Vector2 lastMousePosition;
        private float lastPinchDistance;

        private void Start()
        {
            // 타겟이 없으면 원점을 타겟으로
            if (target == null)
            {
                GameObject targetObj = new GameObject("CameraTarget");
                targetObj.transform.position = Vector3.zero;
                target = targetObj.transform;
            }

            // 초기 거리 설정
            currentDistance = initialDistance;
            targetDistance = initialDistance;
            targetHorizontalAngle = horizontalAngle;
            targetVerticalAngle = verticalAngle;

            UpdateCameraPosition();
        }

        private void Update()
        {
            HandleInput();
            ApplyInertia();
            SmoothUpdate();
            UpdateCameraPosition();
        }

        /// <summary>
        /// 입력 처리 (PC + Mobile)
        /// </summary>
        private void HandleInput()
        {
            // 터치 입력 (모바일)
            if (UnityEngine.Input.touchCount > 0)
            {
                HandleTouchInput();
            }
            // 마우스 입력 (PC)
            else
            {
                HandleMouseInput();
            }
        }

        private void HandleMouseInput()
        {
            // 마우스 드래그로 회전
            if (UnityEngine.Input.GetMouseButtonDown(0))
            {
                isDragging = true;
                lastMousePosition = UnityEngine.Input.mousePosition;
                rotationVelocity = Vector2.zero;
            }
            else if (UnityEngine.Input.GetMouseButtonUp(0))
            {
                isDragging = false;
            }

            if (isDragging)
            {
                Vector2 currentMousePos = UnityEngine.Input.mousePosition;
                Vector2 delta = currentMousePos - lastMousePosition;

                targetHorizontalAngle += delta.x * rotationSpeed * 0.1f;
                targetVerticalAngle -= delta.y * rotationSpeed * 0.1f;
                targetVerticalAngle = Mathf.Clamp(targetVerticalAngle, minVerticalAngle, maxVerticalAngle);

                rotationVelocity = delta * rotationSpeed * 0.1f;
                lastMousePosition = currentMousePos;
            }

            // 스크롤로 줌
            float scrollDelta = UnityEngine.Input.mouseScrollDelta.y;
            if (Mathf.Abs(scrollDelta) > 0.01f)
            {
                targetDistance -= scrollDelta * zoomSpeed;
                targetDistance = Mathf.Clamp(targetDistance, minDistance, maxDistance);
            }
        }

        private void HandleTouchInput()
        {
            if (UnityEngine.Input.touchCount == 1)
            {
                // 한 손 드래그 = 회전
                Touch touch = UnityEngine.Input.GetTouch(0);

                if (touch.phase == TouchPhase.Began)
                {
                    isDragging = true;
                    lastMousePosition = touch.position;
                    rotationVelocity = Vector2.zero;
                }
                else if (touch.phase == TouchPhase.Moved && isDragging)
                {
                    Vector2 delta = touch.deltaPosition;

                    targetHorizontalAngle += delta.x * rotationSpeed * 0.1f;
                    targetVerticalAngle -= delta.y * rotationSpeed * 0.1f;
                    targetVerticalAngle = Mathf.Clamp(targetVerticalAngle, minVerticalAngle, maxVerticalAngle);

                    rotationVelocity = delta * rotationSpeed * 0.1f;
                }
                else if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
                {
                    isDragging = false;
                }
            }
            else if (UnityEngine.Input.touchCount == 2)
            {
                // 두 손 핀치 = 줌
                isDragging = false;

                Touch touch0 = UnityEngine.Input.GetTouch(0);
                Touch touch1 = UnityEngine.Input.GetTouch(1);

                float currentPinchDistance = Vector2.Distance(touch0.position, touch1.position);

                if (touch0.phase == TouchPhase.Began || touch1.phase == TouchPhase.Began)
                {
                    lastPinchDistance = currentPinchDistance;
                }
                else if (touch0.phase == TouchPhase.Moved || touch1.phase == TouchPhase.Moved)
                {
                    float pinchDelta = currentPinchDistance - lastPinchDistance;
                    targetDistance -= pinchDelta * zoomSpeed * 0.01f;
                    targetDistance = Mathf.Clamp(targetDistance, minDistance, maxDistance);
                    lastPinchDistance = currentPinchDistance;
                }
            }
        }

        /// <summary>
        /// 관성 적용
        /// </summary>
        private void ApplyInertia()
        {
            if (!enableInertia || isDragging)
                return;

            if (rotationVelocity.magnitude > 0.01f)
            {
                targetHorizontalAngle += rotationVelocity.x;
                targetVerticalAngle -= rotationVelocity.y;
                targetVerticalAngle = Mathf.Clamp(targetVerticalAngle, minVerticalAngle, maxVerticalAngle);

                rotationVelocity = Vector2.Lerp(rotationVelocity, Vector2.zero, Time.deltaTime * inertiaDamping);
            }
        }

        /// <summary>
        /// 부드러운 값 업데이트
        /// </summary>
        private void SmoothUpdate()
        {
            horizontalAngle = Mathf.SmoothDampAngle(horizontalAngle, targetHorizontalAngle, ref horizontalVelocity, smoothTime);
            verticalAngle = Mathf.SmoothDamp(verticalAngle, targetVerticalAngle, ref verticalVelocity, smoothTime);
            currentDistance = Mathf.Lerp(currentDistance, targetDistance, Time.deltaTime * 10f);
        }

        /// <summary>
        /// 카메라 위치 및 회전 업데이트
        /// </summary>
        private void UpdateCameraPosition()
        {
            if (target == null)
                return;

            // 구면 좌표계를 직교 좌표계로 변환
            float radH = horizontalAngle * Mathf.Deg2Rad;
            float radV = verticalAngle * Mathf.Deg2Rad;

            Vector3 position = new Vector3(
                Mathf.Cos(radV) * Mathf.Sin(radH),
                Mathf.Sin(radV),
                Mathf.Cos(radV) * Mathf.Cos(radH)
            ) * currentDistance;

            Vector3 targetPosition = target.position + targetOffset;
            transform.position = targetPosition + position;
            transform.LookAt(targetPosition);
        }

        /// <summary>
        /// 카메라 위치 리셋
        /// </summary>
        public void ResetView()
        {
            targetHorizontalAngle = 45f;
            targetVerticalAngle = 30f;
            targetDistance = initialDistance;
            rotationVelocity = Vector2.zero;
        }

        /// <summary>
        /// 특정 각도로 카메라 이동
        /// </summary>
        public void SetViewAngle(float horizontal, float vertical)
        {
            targetHorizontalAngle = horizontal;
            targetVerticalAngle = Mathf.Clamp(vertical, minVerticalAngle, maxVerticalAngle);
        }

        /// <summary>
        /// 줌 레벨 설정
        /// </summary>
        public void SetZoom(float distance)
        {
            targetDistance = Mathf.Clamp(distance, minDistance, maxDistance);
        }
    }
}
