using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Cinemachine;

public class PlayerMove : MonoBehaviour
{
    private NavMeshAgent nav;
    private Animator anim;
    private Ray ray;
    private RaycastHit hit;

    private float x;
    private float z;
    private float velocitySpeed;

    CinemachineTransposer ct;
    CinemachineOrbitalTransposer cot;
    private Vector3 pos;
    private Vector3 currPos;
    private string axisNamed = "Mouse X";

    public static bool canMove = true;
    public static bool moving = false;
    public LayerMask moveLayer;

    public GameObject freeCam;
    public GameObject staticCam;
    private bool freeCamActive = false;
    public GameObject spawnPoint;

    private WaitForSeconds approach = new WaitForSeconds(0.3f);

    public GameObject[] playerObjs;

    // Start is called before the first frame update
    void Start()
    {
        nav = GetComponent<NavMeshAgent>();
        anim = GetComponent<Animator>();
        if (freeCam != null)
        {
            CinemachineVirtualCamera freeVcam = freeCam.GetComponent<CinemachineVirtualCamera>();
            if (freeVcam != null)
            {
                ct = freeVcam.GetCinemachineComponent<CinemachineTransposer>();
                if (ct != null)
                {
                    currPos = ct.m_FollowOffset;
                }
            }
            freeCam.SetActive(false);
        }
        if (staticCam != null)
        {
            CinemachineVirtualCamera staticVcam = staticCam.GetComponent<CinemachineVirtualCamera>();
            if (staticVcam != null)
            {
                cot = staticVcam.GetCinemachineComponent<CinemachineOrbitalTransposer>();
            }
            staticCam.SetActive(true);
        }
        freeCamActive = false;
        SaveScript.spawnPoint = spawnPoint;
        SaveScript.theTarget = null;
        SaveScript.invisible = false;
    }

    // Update is called once per frame
    void Update()
    {
        // Calculate velocity speed
        x = nav.velocity.x;
        z = nav.velocity.z;
        velocitySpeed = x + z;

        // Get mouse position
        pos = Input.mousePosition;
        if (ct != null)
        {
            ct.m_FollowOffset = currPos;
        }

        if (Input.GetMouseButtonDown(0))
        {
            if (canMove == true)
            {
                ray = Camera.main.ScreenPointToRay(Input.mousePosition);

                if (Physics.Raycast(ray, out hit, 300, moveLayer))
                {
                    if (hit.transform.gameObject.CompareTag("enemy"))
                    {
                        SaveScript.theTarget = hit.transform.gameObject;
                        nav.isStopped = false;
                        nav.destination = hit.point;
                        StopCoroutine("MoveTo");
                        StartCoroutine("MoveTo");
                    }
                    else
                    {
                        StopCoroutine("MoveTo");
                        SaveScript.theTarget = null;
                        nav.isStopped = false;
                        nav.destination = hit.point;
                    }
                }
            }
        }

        if (velocitySpeed != 0)
        {
            anim.SetBool("sprinting", true);
            moving = true;
        }
        if (velocitySpeed == 0)
        {
            anim.SetBool("sprinting", false);
            moving = false;
        }

        if (Input.GetMouseButton(1))
        {
            if (cot != null)
            {
                cot.m_XAxis.m_InputAxisName = axisNamed;
            }
            if (pos.x != 0 || pos.y != 0)
            {
                currPos = pos / 200;
            }
        }

        if (Input.GetMouseButtonUp(1))
        {
            if (cot != null)
            {
                cot.m_XAxis.m_InputAxisName = null;
                cot.m_XAxis.m_InputAxisValue = 0f;
            }
        }

        if (Input.GetKeyDown(KeyCode.C))
        {
            if (freeCam != null && staticCam != null)
            {
                if (freeCamActive == true)
                {
                    freeCam.SetActive(false);
                    staticCam.SetActive(true);
                    freeCamActive = false;
                }
                else if (freeCamActive == false)
                {
                    freeCam.SetActive(true);
                    staticCam.SetActive(false);
                    freeCamActive = true;
                }
            }
        }

        if (playerObjs != null && playerObjs.Length > 0 && playerObjs[0] != null)
        {
            if (playerObjs[0].activeSelf == true)
            {
                if (SaveScript.invisible == true)
                {
                    for (int i = 0; i < playerObjs.Length; i++)
                    {
                        if (playerObjs[i] != null)
                        {
                            playerObjs[i].SetActive(false);
                        }
                    }
                }
            }
            if (playerObjs[0].activeSelf == false)
            {
                if (SaveScript.invisible == false)
                {
                    for (int i = 0; i < playerObjs.Length; i++)
                    {
                        if (playerObjs[i] != null)
                        {
                            playerObjs[i].SetActive(true);
                        }
                    }
                }
            }
        }
    }

    IEnumerator MoveTo()
    {
        yield return approach;
        nav.isStopped = true;
    }
}
