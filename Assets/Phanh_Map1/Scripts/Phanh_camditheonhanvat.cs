using UnityEngine;

public class Phanh_ThirdPersonCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;

    [Header("Head")]
    // Do cao cua dau tinh tu goc Player
    public float headHeight = 1.7f;

    [Header("Default Camera Position")]

    // Camera cach dau nhan vat bao xa ve phia sau
    public float distanceFromHead = 5f;

    // Camera cao hon dau nhan vat bao nhieu
    public float heightFromHead = 0.8f;

    [Header("Free Look")]
    public float horizontalSensitivity = 3f;
    public float verticalSensitivity = 2f;

    public float minPitch = -60f;
    public float maxPitch = 60f;

    [Header("Smooth")]
    public float positionSmooth = 10f;
    public float rotationSmooth = 10f;
    public float returnSpeed = 5f;

    private float yaw = 0f;
    private float pitch = 0f;

    public bool IsFreeLooking { get; private set; }

    void LateUpdate()
    {
        if (target == null)
            return;

        // ==========================================
        // VI TRI DAU NHAN VAT
        // ==========================================

        Vector3 headPosition =
            target.position +
            Vector3.up * headHeight;

        // ==========================================
        // FREE LOOK
        // ==========================================

        IsFreeLooking = Input.GetMouseButton(0);

        if (IsFreeLooking)
        {
            float mouseX =
                Input.GetAxisRaw("Mouse X");

            float mouseY =
                Input.GetAxisRaw("Mouse Y");

            // Trai / phai
            yaw +=
                mouseX *
                horizontalSensitivity;

            // Len / xuong
            pitch +=
                mouseY *
                verticalSensitivity;

            pitch = Mathf.Clamp(
                pitch,
                minPitch,
                maxPitch
            );
        }
        else
        {
            // ==========================================
            // THA CHUOT -> QUAY VE MAC DINH
            // ==========================================

            yaw =
                Mathf.LerpAngle(
                    yaw,
                    0f,
                    returnSpeed * Time.deltaTime
                );

            pitch =
                Mathf.Lerp(
                    pitch,
                    0f,
                    returnSpeed * Time.deltaTime
                );
        }

        // ==========================================
        // HUONG SAU LUNG PLAYER
        // ==========================================

        Quaternion horizontalRotation =
            Quaternion.Euler(
                0f,
                target.eulerAngles.y + yaw,
                0f
            );

        // ==========================================
        // VI TRI CAMERA
        // ==========================================

        Vector3 backwardDirection =
            horizontalRotation *
            Vector3.back;
        Vector3 desiredPosition =
                    headPosition
                    + backwardDirection * distanceFromHead
                    + Vector3.up * heightFromHead;

        // Di chuyen muot
        transform.position =
            Vector3.Lerp(
                transform.position,
                desiredPosition,
                positionSmooth * Time.deltaTime
            );

        // ==========================================
        // HUONG NHIN MAC DINH
        // ==========================================

        // Camera luon nhin vao dau Player
        Quaternion lookAtHead =
            Quaternion.LookRotation(
                headPosition -
                transform.position
            );

        // ==========================================
        // FREE LOOK LEN / XUONG
        // ==========================================

        Quaternion desiredRotation;

        if (IsFreeLooking)
        {
            Vector3 euler =
                lookAtHead.eulerAngles;

            desiredRotation =
                Quaternion.Euler(
                    euler.x - pitch,
                    target.eulerAngles.y + yaw,
                    0f
                );
        }
        else
        {
            // Mac dinh:
            // Camera nhin thang vao dau
            desiredRotation =
                lookAtHead;
        }

        // ==========================================
        // XOAY MUOT
        // ==========================================

        transform.rotation =
            Quaternion.Slerp(
                transform.rotation,
                desiredRotation,
                rotationSmooth * Time.deltaTime
            );
    }
    // [Claude] Camera trong Scene dat rat xa Player: dung dung cho ngay frame dau, khong bay qua troi 1-2 giay khi vao man / choi lai.
    void Start() { TheoNgay(); }

    public void TheoNgay(){
        if(!target)return;
        yaw=pitch=0;
        Vector3 head=target.position+Vector3.up*headHeight;
        transform.position=head-target.forward*distanceFromHead+Vector3.up*heightFromHead;
        transform.rotation=Quaternion.LookRotation(head-transform.position);
    }}
