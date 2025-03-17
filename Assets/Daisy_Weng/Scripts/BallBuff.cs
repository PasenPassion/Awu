using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using DG.Tweening;
using System.Collections;
public enum BallType
{
    Blue,
    Yellow
}
/// <summary>
/// 球的不同buff
/// </summary>
public class BallBuff : MonoBehaviour
{

    public enum BallBuffType
    {
        Dash,//推进
        Orderd//有序化
    }
    public bool haveBall = false;
    public BallType currentBall;

    Animator animator;

    public bool isAbsorb = false;
    public List<GameObject> ceilList = new();
    int currentCeilIndex = 0;//当前选中的细胞索引
    GameObject absorbObj;
    [Tooltip("准星")]
    public GameObject sightObj;
    public float speed = 5f;
    public Vector3 offset;
    //吸附状态下，右摇杆切换细胞的冷却时间
    float RS_coolDownTime = 0.3f;
    float RS_lastTime = 0;
    public Ease easeType = Ease.InOutBounce;

    private Coroutine vibrateCoroutine;
    [Tooltip("摄像机相对玩家的位置")]
    Vector3 cameraOriginPos;
    void Start()
    {
        cameraOriginPos = Camera.main.transform.localPosition;
        Debug.Log("cameraOriginPos:" + cameraOriginPos);
        animator = GetComponent<Animator>();
        //初始化细胞列表
        var ceilObjs = GameObject.FindGameObjectsWithTag("Ceil");
        foreach (var obj in ceilObjs)
        {
            ceilList.Add(obj);
        }
        ceilList.Sort((x, y) => x.transform.position.x.CompareTo(y.transform.position.x));
        currentCeilIndex = ceilList.Count / 2;
        absorbObj = ceilList[currentCeilIndex];
        sightObj.transform.position = absorbObj.transform.position;
        sightObj.SetActive(false);
    }

    void Update()
    {
        if (haveBall)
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
                        Debug.Log("Enter Absorb");
                        isAbsorb = true;
                        absorbObj = ceilList[currentCeilIndex];
                        MoveCamera(true);
                        sightObj.transform.position = absorbObj.transform.position;
                        sightObj.SetActive(true);
                        if (vibrateCoroutine == null)
                            vibrateCoroutine = StartCoroutine(VibrateController(0.1f, 0.5f, 1f));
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
                            MoveSelectedCeil(1);
                            RS_lastTime = Time.time;
                        }
                        else if (rightTrigger.x < -0.5f)
                        {
                            MoveSelectedCeil(-1);
                            RS_lastTime = Time.time;
                        }
                    }
                    //A键吸附
                    if (gamepad.aButton.wasPressedThisFrame && absorbObj != null)
                    {

                        isAbsorb = false;
                        sightObj.SetActive(false);
                        MoveCamera(false);
                        var distance = Vector3.Distance(transform.position, absorbObj.transform.position + offset);
                        transform.DOMove(absorbObj.transform.position + offset, distance / speed).SetEase(easeType).
                            OnComplete(() =>
                            {
                                //if (vibrateCoroutine == null)
                                //    vibrateCoroutine = StartCoroutine(VibrateController(0.1f, 0.2f, 0.5f));
                            });
                        if (vibrateCoroutine == null)
                            vibrateCoroutine = StartCoroutine(VibrateController(distance / speed, 0.2f, 0.5f));
                    }
                    //B键退出吸附状态
                    if (gamepad.bButton.wasPressedThisFrame)
                    {
                        isAbsorb = false;
                        sightObj.SetActive(false);
                        MoveCamera(false);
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
        MoveCamera(true);
        sightObj.transform.position = absorbObj.transform.position;
        if (vibrateCoroutine == null)
            vibrateCoroutine = StartCoroutine(VibrateController(0.1f, 0.2f, 0.5f));
    }
    void MoveCamera(bool isAbsorb)
    {
        if (!isAbsorb)
        {
            // 退出吸附状态时，恢复相机初始位置
            Camera.main.transform.DOLocalMove(cameraOriginPos, 1f).SetEase(easeType);
        }
        else
        {
            // 计算玩家到目标物体的方向
            Vector3 absorbDirection = (absorbObj.transform.position - transform.position).normalized;
            // 让相机稍微朝目标方向移动，但不会过度拉远
            Vector3 newCamPos = cameraOriginPos + absorbDirection * 3f;  // 适当调整数值
            Camera.main.transform.DOLocalMove(newCamPos, 1f).SetEase(easeType);
        }
    }

    /// <summary>
    /// 抱上球了
    /// </summary>
    /// <param name="ballType">球的类型</param>
    public void HaveBall(bool have, BallType ballType)
    {
        if (have)
        {
            haveBall = true;
            currentBall = ballType;
            //ballBuffType = (int)ballType;
        }
        else
        {
            haveBall = false;
        }

    }
    /// <summary>
    /// 设置震动
    /// </summary>
    /// <param name="duration">持续时间</param>
    /// <param name="lowFrequency">低频</param>
    /// <param name="highFrequency">高频</param>
    IEnumerator VibrateController(float duration, float lowFrequency, float highFrequency)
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
