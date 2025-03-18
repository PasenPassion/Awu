using UnityEngine;
using UnityEngine.InputSystem;
using System.Collections;
using Unity.VisualScripting;
using DG.Tweening;

public class PlayerController : MonoBehaviour
{
    [SerializeField] float MoveSpeedWithBubble;
    [SerializeField] float MoveSpeedWithoutBubble;
    float MoveSpeed;
    [SerializeField] float JumpForce;
    [SerializeField] float VibrationDuration; // 震动持续时间（秒）
    [SerializeField] Vector3 Bound;
    //[SerializeField] Vector2 PickPositionOffset;
    [SerializeField] float PutPositionOffset;
    private float horizontal;
    private float vertical;
    private Gamepad gamepad; // 手柄震动支持
    private Coroutine vibrationCoroutine; // 震动协程句柄，确保不会重复开启多个震动
    private bool isPickUping;
    GameObject Bubble;
    [SerializeField] Transform bubblePos;
    void Start()
    {
        gamepad = Gamepad.current;
        if (isPickUping) { MoveSpeed = MoveSpeedWithBubble; }
        if (!isPickUping) { MoveSpeed = MoveSpeedWithoutBubble; }
    }

    void Move()
    {

        horizontal = Input.GetAxis("Horizontal");
        vertical = Input.GetAxis("Vertical");
        Vector3 moveDirection = new Vector3(horizontal, 0f, vertical);
        if (moveDirection.magnitude > 0.1f) // 避免极小输入导致的问题
        {
            moveDirection = transform.TransformDirection(moveDirection);
            transform.Translate(moveDirection * MoveSpeed * Time.deltaTime, Space.Self);
            if (horizontal > 0)
            {
                transform.localScale = new Vector3(Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
            }
            else if (horizontal < 0)
            {
                transform.localScale = new Vector3(-Mathf.Abs(transform.localScale.x), transform.localScale.y, transform.localScale.z);
            }
        }
    }

    private void OnTriggerEnter(Collider collision)
    {
        if (collision.CompareTag("Jump"))
        {
            Jump();
        }
        if (collision.CompareTag("Danger"))
        {
            if (vibrationCoroutine == null) // 避免重复开启震动
            {
                vibrationCoroutine = StartCoroutine(VibrateForSeconds(VibrationDuration));
            }
        }
    }
    void PickAndPut()
    {
        Collider[] hitColliders = Physics.OverlapBox(gameObject.transform.position, Bound, Quaternion.identity, -1, QueryTriggerInteraction.UseGlobal);
        Collider closestTable = null;
        float minDistance = float.MaxValue;

        foreach (Collider collider in hitColliders)
        {

            if (collider.CompareTag("Table"))
            {
                float distance = Vector3.Distance(transform.position, collider.transform.position);
                if (distance < minDistance)
                {
                    minDistance = distance;
                    closestTable = collider;
                }
            }
        }
        if (closestTable != null)
        {
            float bubbleDirection = closestTable.transform.position.x - transform.position.x; // 球相对角色的位置

            if ((transform.localScale.x > 0 && bubbleDirection >= 0) || (transform.localScale.x < 0 && bubbleDirection <= 0))
            {
                var gamepad = Gamepad.current;
                if (gamepad != null)
                {
                    if (gamepad.xButton.wasPressedThisFrame)
                    {
                        if (isPickUping && closestTable.transform.childCount == 0)
                        {
                            Put(closestTable);
                        }
                        else if (!isPickUping && closestTable.transform.childCount > 0)
                        {
                            Pick(closestTable);
                        }
                    }
                }
                //if (Input.GetButtonDown("Pick"))
                //{
                //    if (isPickUping && closestTable.transform.childCount == 0)
                //    {
                //        Put(closestTable);
                //    }
                //   else if (!isPickUping && closestTable.transform.childCount > 0)
                //    {
                //        Pick(closestTable);
                //    }
                //}
            }
        }

    }
    private void DrawOverlapBox(Vector3 center, Vector3 size, Quaternion rotation)
    {
        // 获取OverlapBox的8个角点  
        Vector3[] corners = new Vector3[8];
        Vector3 halfSize = size * 0.5f;

        corners[0] = center + rotation * new Vector3(-halfSize.x, -halfSize.y, -halfSize.z);
        corners[1] = center + rotation * new Vector3(halfSize.x, -halfSize.y, -halfSize.z);
        corners[2] = center + rotation * new Vector3(halfSize.x, -halfSize.y, halfSize.z);
        corners[3] = center + rotation * new Vector3(-halfSize.x, -halfSize.y, halfSize.z);
        corners[4] = center + rotation * new Vector3(-halfSize.x, halfSize.y, -halfSize.z);
        corners[5] = center + rotation * new Vector3(halfSize.x, halfSize.y, -halfSize.z);
        corners[6] = center + rotation * new Vector3(halfSize.x, halfSize.y, halfSize.z);
        corners[7] = center + rotation * new Vector3(-halfSize.x, halfSize.y, halfSize.z);

        // 绘制边界线  
        for (int i = 0; i < 4; i++) // 底部矩形  
        {
            Debug.DrawLine(corners[i], corners[(i + 1) % 4], Color.red);
            Debug.DrawLine(corners[i + 4], corners[(i + 1) % 4 + 4], Color.red); // 顶部矩形  
            Debug.DrawLine(corners[i], corners[i + 4], Color.red); // 连接上下矩形  
        }
    }
    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Danger"))
        {
            StopVibration(); // 确保退出时停止震动
        }
    }

    IEnumerator VibrateForSeconds(float duration)
    {
        if (gamepad != null)
        {
            gamepad.SetMotorSpeeds(0.3f, 0.3f); // 设置震动
            yield return new WaitForSeconds(duration); // 震动 `duration` 秒
            StopVibration();
        }
    }

    void StopVibration()
    {
        if (gamepad != null)
        {
            gamepad.SetMotorSpeeds(0f, 0f); // 停止震动
        }
        vibrationCoroutine = null; // 允许下次进入时重新震动
    }

    void Jump()
    {
        GetComponent<Rigidbody>().AddForce(0, JumpForce, 0, ForceMode.Impulse);
    }
    void Pick(Collider collider)
    {
        Bubble = collider.transform.GetChild(0).gameObject;
        Bubble.SetActive(false);
        Bubble.transform.parent = transform;
        Bubble.transform.position = bubblePos.position;
        //Bubble.transform.position=new Vector3(transform.position.x+PickPositionOffset.x, transform.position.y+PickPositionOffset.y, 0);
        Bubble.SetActive(true);
        MoveSpeed = MoveSpeedWithBubble;
        isPickUping = true;
        GetComponent<BallBuff>().HaveBall(true, BallType.Blue, Bubble.transform);
    }
    void Put(Collider collider)
    {
        Bubble.SetActive(false);
        Bubble.transform.parent = collider.transform;
        Bubble.transform.position = new Vector3(collider.transform.position.x, collider.transform.position.y + PutPositionOffset, collider.transform.position.z);
        Bubble.SetActive(true);
        MoveSpeed = MoveSpeedWithoutBubble;
        isPickUping = false;
        GetComponent<BallBuff>().HaveBall(false, BallType.Blue, null);
        Bubble = null;
    }

    void Update()
    {
        Move();
        PickAndPut();

        //DrawOverlapBox(transform.position, Bound, Quaternion.identity);
    }

    /*private void OnDestroy()
    {
        StopVibration(); // 防止角色销毁时仍然震动
    }*/
}
