using System.Collections.Generic;
using UnityEngine;

public class Outpost : GameBase
{
    private class Drone
    {
        public GameObject Body;
        public float Health, Speed;
    }
    private class Bolt
    {
        public GameObject Body;
        public Vector3 Direction;
        public float Life = 1.4f;
    }
    private readonly List<Drone> drones = new List<Drone>();
    private readonly List<Bolt> bolts = new List<Bolt>();
    private GameObject ship, core;
    private int wave = 1, kills, health = 100;
    private float fireTimer, spawnTimer, transition = 1.5f;
    private int remaining = 5, damage = 1;
    private float fireDelay = .27f, speed = 5.6f, pulseCooldown;
    private const float PulseRecharge = 12f;
    private bool failed, won, chooseUpgrade;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot() => new GameObject("Orbital Outpost").AddComponent<Outpost>();

    private void Start()
    {
        SetupCamera(new Vector3(0, 18, 0), new Vector3(90, 0, 0), 10f);
        Shape(PrimitiveType.Cube, "Arena", new Vector3(0,-.3f,0), new Vector3(18,.2f,16), Ink * 2);
        for (int x = -8; x <= 8; x += 2)
            Shape(PrimitiveType.Cube, "Grid", new Vector3(x,-.17f,0), new Vector3(.025f,.01f,16), Cyan * .23f);
        for (int z = -8; z <= 8; z += 2)
            Shape(PrimitiveType.Cube, "Grid", new Vector3(0,-.17f,z), new Vector3(18,.01f,.025f), Cyan * .23f);
        core = Shape(PrimitiveType.Cylinder, "Outpost core", new Vector3(0,.1f,0), new Vector3(1.6f,.15f,1.6f), Gold * .45f);
        ship = Shape(PrimitiveType.Capsule, "Defender", new Vector3(0,.5f,-2), new Vector3(.85f,.5f,1.1f), Cyan);
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.R)) { Restart(); return; }
        if (failed || won) return;
        if (chooseUpgrade)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1)) Upgrade(1);
            else if (Input.GetKeyDown(KeyCode.Alpha2)) Upgrade(2);
            else if (Input.GetKeyDown(KeyCode.Alpha3)) Upgrade(3);
            return;
        }
        float dt = Time.deltaTime;
        pulseCooldown = Mathf.Max(0, pulseCooldown - dt);
        if (Input.GetKeyDown(KeyCode.E) && pulseCooldown <= 0)
        {
            pulseCooldown = PulseRecharge;
            for (int i = drones.Count - 1; i >= 0; i--)
            {
                Drone drone = drones[i];
                if (Vector3.Distance(drone.Body.transform.position, ship.transform.position) > 3f) continue;
                Destroy(drone.Body);
                drones.RemoveAt(i);
                kills++;
            }
        }
        Vector2 move = Movement();
        Vector3 position = ship.transform.position + new Vector3(move.x,0,move.y) * speed * dt;
        ship.transform.position = new Vector3(Mathf.Clamp(position.x,-8.4f,8.4f),.5f,Mathf.Clamp(position.z,-7.4f,7.4f));
        Ray ray = View.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.up,new Vector3(0,.5f,0));
        if (plane.Raycast(ray,out float distance))
        {
            Vector3 aim = ray.GetPoint(distance) - ship.transform.position;
            if (aim.sqrMagnitude > .001f) ship.transform.rotation = Quaternion.LookRotation(aim);
        }
        fireTimer -= dt;
        if ((Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space)) && fireTimer <= 0)
        {
            var obj = Shape(PrimitiveType.Sphere, "Pulse", ship.transform.position + ship.transform.forward * .6f, Vector3.one * .25f, Gold);
            bolts.Add(new Bolt { Body = obj, Direction = ship.transform.forward });
            fireTimer = fireDelay;
        }
        transition -= dt;
        spawnTimer -= dt;
        if (transition <= 0 && remaining > 0 && spawnTimer <= 0)
        {
            Spawn(); remaining--; spawnTimer = Mathf.Max(.25f,.7f-wave*.065f);
        }
        for (int i = bolts.Count - 1; i >= 0; i--)
        {
            Bolt bolt = bolts[i];
            Vector3 old = bolt.Body.transform.position;
            Vector3 next = old + bolt.Direction * 16f * dt;
            bolt.Body.transform.position = next; bolt.Life -= dt;
            bool hit = false;
            for (int j = drones.Count - 1; j >= 0; j--)
            {
                Drone drone = drones[j];
                Vector3 segment = next - old;
                float t = segment.sqrMagnitude > 0 ? Mathf.Clamp01(Vector3.Dot(drone.Body.transform.position-old,segment)/segment.sqrMagnitude) : 0;
                if (Vector3.Distance(old+segment*t,drone.Body.transform.position) > .65f) continue;
                drone.Health -= damage; hit = true;
                if (drone.Health <= 0) { Destroy(drone.Body); drones.RemoveAt(j); kills++; }
                break;
            }
            if (hit || bolt.Life <= 0) { Destroy(bolt.Body); bolts.RemoveAt(i); }
        }
        for (int i = drones.Count - 1; i >= 0; i--)
        {
            Drone drone = drones[i];
            drone.Body.transform.position = Vector3.MoveTowards(drone.Body.transform.position, new Vector3(0,.5f,0), drone.Speed*dt);
            if (drone.Body.transform.position.sqrMagnitude < 1.4f)
            {
                health = Mathf.Max(0,health-15); Destroy(drone.Body); drones.RemoveAt(i);
            }
        }
        core.GetComponent<Renderer>().material.color = Color.Lerp(Coral,Gold,health/100f);
        if (health == 0) { failed = true; return; }
        if (remaining == 0 && drones.Count == 0)
        {
            if (wave == 5) won = true;
            else chooseUpgrade = true;
        }
    }

    private void Spawn()
    {
        int edge = Random.Range(0,4);
        Vector3 position = edge < 2 ? new Vector3(edge == 0 ? -8.5f : 8.5f,.5f,Random.Range(-7f,7f))
            : new Vector3(Random.Range(-8f,8f),.5f,edge == 2 ? -7.5f : 7.5f);
        var obj = Shape(PrimitiveType.Sphere, "Raid drone",position,Vector3.one*.9f,Coral);
        drones.Add(new Drone { Body = obj, Health = 1 + (wave-1)/2, Speed = 1.1f + wave*.22f });
    }

    private void Upgrade(int choice)
    {
        if (!chooseUpgrade) return;
        if (choice == 1) damage++;
        else if (choice == 2) fireDelay = Mathf.Max(.09f,fireDelay*.7f);
        else { health = Mathf.Min(100,health+40); speed += .4f; }
        wave++; remaining = 5 + (wave-1)*3; transition = 1.5f; chooseUpgrade = false;
    }

    private void OnGUI()
    {
        BeginHUD("ORBITAL OUTPOST", $"Wave  {wave}/5    Core  {health}%    Kills  {kills}");
        GUI.Label(new Rect(30,132,440,28),"WASD move • Mouse aim • Click fire • E pulse • R reset",Small);
        GUI.Label(new Rect(30,160,440,28), pulseCooldown <= 0 ? "Defense pulse ready [E]" : $"Defense pulse: {pulseCooldown:0.0}s",Small);
        GUI.Label(new Rect(30,188,440,28),$"Damage {damage}   Fire interval {fireDelay:0.00}s",Small);
        if (failed || won) { EndScreen(won ? "Outpost secured" : "Core destroyed",$"Drones eliminated: {kills}"); return; }
        if (chooseUpgrade)
        {
            GUI.Box(new Rect(480, 16, 310, 190), "Choose one upgrade");
            if (GUI.Button(new Rect(500,52,270,40),"1  •  Stronger pulse")) Upgrade(1);
            if (GUI.Button(new Rect(500,99,270,40),"2  •  Rapid fire")) Upgrade(2);
            if (GUI.Button(new Rect(500,146,270,40),"3  •  Repair + speed")) Upgrade(3);
        }
    }
}
