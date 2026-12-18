using System.Collections.Generic;
using System;
using UnityEngine;
using System.IO;
using Unity.VisualScripting;

[Serializable]
// path for enemies
public class EnemyPath
{   
    public GameObject pathObject;
    public Transform startingPoint;

    [NonSerialized]
    public Transform[] points;
    public void FindWaypoints()
    {
        Transform[] waypoints = pathObject.GetComponentsInChildren<Transform>(true);
        List<Transform> waypointList = new();
        foreach (Transform w in waypoints)
        {
            if (w != pathObject.transform)
            {
                waypointList.Add(w);
            }
        }
        points = waypointList.ToArray();
    }

}
public class ElfSpawner : MonoBehaviour
{
    [SerializeField] private GameObject elfPrefab;
    [SerializeField] private DamageOverlay damageOverlay;
    [SerializeField] private float fovAngle;
    [SerializeField] private float fov;
    [SerializeField] private GameObject player;
    [SerializeField] private List<EnemyPath> enemyPaths;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        foreach (EnemyPath e in enemyPaths)
        {
            Debug.Log(e.startingPoint.position);
            e.FindWaypoints();
            GameObject elf = Instantiate(elfPrefab, e.startingPoint.position, e.startingPoint.rotation);
            ElfManager elfManager = elf.GetComponent<ElfManager>();
            elfManager.waypoints = e.points;
            elfManager.fovAngle = fovAngle;
            elfManager.fov = fov;
            elfManager.player = player;
            elfManager.damageOverlay = damageOverlay;
        }
    }

}
