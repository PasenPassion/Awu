using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;
using System.Collections;
public enum BallType
{
    Blue,//推进
    Yellow//有序化
}
/// <summary>
/// 球的不同buff
/// </summary>
public class BallBuff : MonoBehaviour
{
    [Header("当前球")]
    [SerializeField] bool haveBall = false;
    [SerializeField] BallType currentBall;
    Transform ballTransform;

    [Header("吸附能力相关")]
    public bool isAbsorb = false;
    public List<GameObject> ceilList = new();
    int currentCeilIndex = 0;//当前选中的细胞索引
    GameObject absorbObj;
    [Tooltip("准星")]
    public GameObject sightObj;
    [Tooltip("吸附速度")]
    public float speed = 5f;
    [Tooltip("吸附目标点偏移")]
    public Vector3 absorbOffset;
    //吸附状态下，右摇杆切换细胞的冷却时间
    float RS_coolDownTime = 0.3f;
    float RS_lastTime = 0;
    public Ease easeType = Ease.InOutBounce;

    Animator animator;
    SpriteRenderer spriteRenderer;
    private Coroutine vibrateCoroutine = null;//震动协程

    [Header("相机相关设置")]
    [Tooltip("摄像机初始相对玩家的位置")]
    Vector3 cameraOriginLocalPos;
    [Tooltip("相机偏移程度")]
    [SerializeField] float cameraOffsetDegree;
    [Tooltip("玩家和细胞的最大距离，超出这个距离就拉远相机")]
    [SerializeField] float maxDistance;
    void Start()
    {
        cameraOriginLocalPos = Camera.main.transform.localPosition;
        spriteRenderer = GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        //初始化细胞列表
        var ceilObjs = GameObject.FindGameObjectsWithTag("Ceil");
        foreach (var obj in ceilObjs)
        {
            ceilList.Add(obj);
        }
        ceilList.Sort((x, y) => x.transform.position.x.CompareTo(y.transform.position.x));//从左到右排序
        ExitChooseAbsorbCeil();
    }
    /// <summary>
    /// 退出吸附状态
    /// </summary>
    void ExitChooseAbsorbCeil()
    {
        isAbsorb = false;
        absorbObj = ceilList[currentCeilIndex];
        //设置准星
        sightObj.transform.position = absorbObj.transform.position;
        sightObj.SetActive(false);
        MoveCamera();
    }
    /// <summary>
    /// 进入吸附状态
    /// </summary>
    void EnterChooseAbsorbCeil()
    {
        isAbsorb = true;
        absorbObj = ceilList[currentCeilIndex];
        sightObj.transform.position = absorbObj.transform.position;
        sightObj.SetActive(true);
        if (vibrateCoroutine == null)
            vibrateCoroutine = StartCoroutine(VibrateController(0.1f, 0.5f, 1f));
        MoveCamera();
    }
    void Update()
    {
        //更新图层
        spriteRenderer.sortingOrder = (int)transform.position.z * -100;
        if (haveBall)
        {
            ballTransform.GetComponent<SpriteRenderer>().sortingOrder = (int)transform.position.z * -100;
            if (currentBall == BallType.Blue)
            {
                if (!isAbsorb)
                {
                    var gamepad = Gamepad.current;
                    if (gamepad != null)
                    {
                        var rightTrigger = gamepad.rightTrigger.ReadValue();
                        //长按RT进入吸附状态
                        if (rightTrigger > 0.5f)
                        {
                            EnterChooseAbsorbCeil();
                        }
                    }
                    else
                    {
                        Debug.Log("No gamepad found");
                    }
                }
                else
                {
                    var gamepad = Gamepad.current;
                    if (gamepad != null)
                    {
                        var rightTrigger = gamepad.rightStick.ReadValue();
                        //右摇杆切换细胞
                        if (Time.time - RS_lastTime > RS_coolDownTime)
                        {
                            if (rightTrigger.x > 0.5f)
                            {
                                //右移
                                MoveSelectedCeil(1);
                                RS_lastTime = Time.time;
                            }
                            else if (rightTrigger.x < -0.5f)
                            {
                                //左移
                                MoveSelectedCeil(-1);
                                RS_lastTime = Time.time;
                            }
                        }
                        //A键吸附
                        if (gamepad.aButton.wasPressedThisFrame && absorbObj != null)
                        {

                            ExitChooseAbsorbCeil();
                            var distance = Vector3.Distance(transform.position, absorbObj.transform.position + absorbOffset);
                            transform.DOMove(absorbObj.transform.position + absorbOffset, distance / speed).SetEase(easeType).
                                OnComplete(() =>
                                {
                                    ////到位后震动
                                    //if (vibrateCoroutine == null)
                                    //    vibrateCoroutine = StartCoroutine(VibrateController(0.1f, 0.2f, 0.5f));
                                });
                            //吸附过程震动
                            if (vibrateCoroutine == null)
                                vibrateCoroutine = StartCoroutine(VibrateController(distance / speed));
                        }
                        //B键退出吸附状态
                        if (gamepad.bButton.wasPressedThisFrame)
                        {
                            ExitChooseAbsorbCeil();
                        }
                    }

                }
            }

        }
    }
    void MoveSelectedCeil(int direction)
    {
        currentCeilIndex += direction;
        if (currentCeilIndex >= ceilList.Count)
        {
            currentCeilIndex = 0;
        }

        if (currentCeilIndex < 0)
        {
            currentCeilIndex = ceilList.Count - 1;
        }
        absorbObj = ceilList[currentCeilIndex];
        sightObj.transform.position = absorbObj.transform.position;
        if (vibrateCoroutine == null)
            vibrateCoroutine = StartCoroutine(VibrateController(0.1f));
        MoveCamera();
    }
    void MoveCamera()
    {
        if (!isAbsorb)
        {
            // 退出吸附状态时，恢复相机初始位置
            Camera.main.transform.DOLocalMove(cameraOriginLocalPos, 1f).SetEase(easeType);
        }
        else
        {
            var cameraTransform = Camera.main.transform;

            Vector3 vec = absorbObj.transform.position + absorbOffset - transform.position;
            Vector3 midPoint = (absorbObj.transform.position + absorbOffset + transform.position) / 2f;
            //var distance = Vector3.Magnitude(vec);
            // 计算玩家到选中细胞的方向
            Vector3 direction = vec.normalized;
            //direction.x = -direction.x;

            // 计算相机的目标位置
            Vector3 newCamPos = cameraOriginLocalPos + direction * cameraOffsetDegree;
            //newCamPos.x = midPoint.x - transform.position.x;//移到中点
            if (transform.localScale.x < 0)
            {
                newCamPos.x = -newCamPos.x;
            }
            // 平滑移动相机
            cameraTransform.DOLocalMove(newCamPos, 1f).SetEase(easeType);
        }
    }

    /// <summary>
    /// 抱上球了
    /// </summary>
    /// <param name="ballType">球的类型</param>
    public void HaveBall(bool have, BallType ballType, Transform ball)
    {
        if (have)
        {
            haveBall = true;
            currentBall = ballType;
        }
        else
        {
            haveBall = false;
        }
        ballTransform = ball;
    }
    /// <summary>
    /// 设置震动
    /// </summary>
    /// <param name="duration">持续时间</param>
    /// <param name="lowFrequency">低频</param>
    /// <param name="highFrequency">高频</param>
    IEnumerator VibrateController(float duration, float lowFrequency = 0.2f, float highFrequency = 0.5f)
    {
        //获取当前手柄
        var gamepad = Gamepad.current;
        if (gamepad != null)
        {
            //设置震动强度（低频和高频马达）
            gamepad.SetMotorSpeeds(lowFrequency, highFrequency);
            //Invoke("ResetVibration", duration);
        }
        yield return new WaitForSeconds(duration);
        gamepad.SetMotorSpeeds(0, 0);//停止震动
        vibrateCoroutine = null;
    }
}
