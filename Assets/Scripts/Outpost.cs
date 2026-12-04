using System.Collections.Generic;
using UnityEngine;

public class Outpost : MonoBehaviour
{
    private class Enemy
    {
        public Transform Body;
        public int Segment;
        public float Health, Speed;
    }
    private class Turret
    {
        public Transform Body, Head;
        public int Level=1;
        public float Cooldown;
    }
    private class Pad
    {
        public Transform Body;
        public Turret Tower;
    }
    private class Shot
    {
        public LineRenderer Line;
        public float Life;
    }

    private readonly Vector3[] route = {
        new Vector3(-9,.35f,5),new Vector3(-4,.35f,5),new Vector3(-4,.35f,-3),
        new Vector3(2,.35f,-3),new Vector3(2,.35f,3),new Vector3(8,.35f,3)
    };
    private readonly Vector3[] locations = {
        new Vector3(-7,.12f,2),new Vector3(-1,.12f,6),new Vector3(-6,.12f,-2),
        new Vector3(-1,.12f,-.4f),new Vector3(4,.12f,-5),new Vector3(5,.12f,0),new Vector3(5,.12f,6)
    };
    private readonly List<Enemy> enemies = new List<Enemy>();
    private readonly List<Pad> pads = new List<Pad>();
    private readonly List<Shot> shots = new List<Shot>();
    private readonly Dictionary<Color,Material> materials = new Dictionary<Color,Material>();
    private Camera overhead;
    private int credits=140, health=100, wave, queued, selected=-1;
    private float spawnTimer;
    private bool active, won, lost;
    private Material beam;
    private readonly Color sand=new Color(.58f,.47f,.36f);
    private readonly Color track=new Color(.24f,.24f,.22f);
    private readonly Color copper=new Color(.9f,.52f,.23f);
    private readonly Color steel=new Color(.32f,.46f,.49f);
    private readonly Color signal=new Color(.49f,.86f,.71f);
    private const int TowerCost=50, LastWave=5;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Boot()=>new GameObject("Orbital Outpost").AddComponent<Outpost>();

    private Transform Make(PrimitiveType type,string name,Vector3 pos,Vector3 scale,Color color,Transform parent=null)
    {
        GameObject body=GameObject.CreatePrimitive(type);
        body.name=name;
        body.transform.SetParent(parent==null?transform:parent,false);
        body.transform.localPosition=pos;body.transform.localScale=scale;
        Renderer renderer=body.GetComponent<Renderer>();
        if(!materials.TryGetValue(color,out Material material))
        {
            material=new Material(renderer.sharedMaterial);material.color=color;materials.Add(color,material);
        }
        renderer.sharedMaterial=material;
        body.GetComponent<Collider>().enabled=false;
        return body.transform;
    }

    private void Start()
    {
        overhead=new GameObject("Tactical camera").AddComponent<Camera>();
        overhead.transform.SetParent(transform);
        overhead.transform.position=new Vector3(11,17,-16);
        overhead.transform.LookAt(Vector3.zero);
        overhead.orthographic=true;overhead.orthographicSize=10.2f;
        overhead.backgroundColor=new Color(.15f,.19f,.22f);
        overhead.clearFlags=CameraClearFlags.SolidColor;
        var light=new GameObject("Solar light").AddComponent<Light>();
        light.transform.SetParent(transform);light.type=LightType.Directional;
        light.intensity=1.4f;light.color=new Color(1,.90f,.76f);
        light.transform.rotation=Quaternion.Euler(40,-35,0);
        Make(PrimitiveType.Cube,"Landing ground",new Vector3(0,-.34f,0),new Vector3(20,.6f,16),sand);
        for(int i=0;i<route.Length-1;i++)
        {
            Vector3 a=route[i],b=route[i+1],center=(a+b)*.5f;
            center.y=.015f;
            Vector3 size=new Vector3(Mathf.Abs(a.x-b.x)+1.15f,.08f,Mathf.Abs(a.z-b.z)+1.15f);
            Make(PrimitiveType.Cube,"Drone route",center,size,track);
        }
        for(int i=0;i<locations.Length;i++)
        {
            Transform pad=Make(PrimitiveType.Cylinder,$"Build pad {i+1}",locations[i],new Vector3(.85f,.12f,.85f),steel);
            Make(PrimitiveType.Cylinder,"Pad marker",locations[i]+Vector3.up*.14f,new Vector3(.33f,.025f,.33f),copper);
            pads.Add(new Pad{Body=pad});
        }
        Make(PrimitiveType.Cube,"Outpost wall",new Vector3(8,.36f,3),new Vector3(2.2f,.7f,2.2f),steel);
        Make(PrimitiveType.Cylinder,"Reactor",new Vector3(8,1.1f,3),new Vector3(.85f,.7f,.85f),signal);
        for(int i=0;i<10;i++)
        {
            Vector3 pos=new Vector3(-9+i*2f,.15f,-7.2f);
            Make(PrimitiveType.Sphere,"Moon rock",pos,new Vector3(.7f,.4f,.55f),track);
        }
        Shader shader=Shader.Find("Sprites/Default");
        if(shader!=null) { beam=new Material(shader);beam.color=signal; }
    }

    private void BeginWave()
    {
        if(active||lost||won||wave>=LastWave) return;
        wave++;queued=5+wave*3;spawnTimer=.3f;active=true;
    }

    private void Build()
    {
        if(selected<0||credits<TowerCost||pads[selected].Tower!=null) return;
        Pad pad=pads[selected];
        var root=new GameObject($"Turret {selected+1}").transform;
        root.SetParent(transform);root.position=locations[selected];
        Make(PrimitiveType.Cylinder,"Foundation",new Vector3(0,.25f,0),new Vector3(.73f,.25f,.73f),steel,root);
        Transform head=new GameObject("Rotating head").transform;
        head.SetParent(root,false);head.localPosition=new Vector3(0,.85f,0);
        Make(PrimitiveType.Cube,"Gun housing",Vector3.zero,new Vector3(.7f,.55f,.7f),copper,head);
        Make(PrimitiveType.Cube,"Barrel",new Vector3(0,.06f,.65f),new Vector3(.18f,.18f,1.05f),steel,head);
        pad.Tower=new Turret{Body=root,Head=head};
        credits-=TowerCost;
    }

    private int UpgradePrice(Turret tower)=>40+tower.Level*15;
    private void Upgrade()
    {
        if(selected<0) return;
        Turret tower=pads[selected].Tower;
        if(tower==null||tower.Level>=3||credits<UpgradePrice(tower)) return;
        credits-=UpgradePrice(tower);tower.Level++;
        tower.Head.localScale=Vector3.one*(1+(tower.Level-1)*.12f);
    }

    private void SelectFromMouse()
    {
        Ray ray=overhead.ScreenPointToRay(Input.mousePosition);
        if(!new Plane(Vector3.up,Vector3.zero).Raycast(ray,out float distance)) return;
        Vector3 point=ray.GetPoint(distance);
        selected=-1;
        for(int i=0;i<pads.Count;i++)
            if(Vector3.Distance(point,locations[i])<.85f) { selected=i;break; }
    }

    private void Update()
    {
        if(Input.GetKeyDown(KeyCode.R)) { gameObject.SetActive(false);Destroy(gameObject);Boot();return; }
        float dt=Time.deltaTime;
        TickShots(dt);
        if(won||lost) return;
        for(int i=0;i<pads.Count;i++)
            if(Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1+i))) selected=i;
        if(Input.GetMouseButtonDown(0)&&Input.mousePosition.y<Screen.height*.78f) SelectFromMouse();
        if(Input.GetKeyDown(KeyCode.B)) Build();
        if(Input.GetKeyDown(KeyCode.U)) Upgrade();
        if(Input.GetKeyDown(KeyCode.Space)) BeginWave();
        if(!active) return;
        spawnTimer-=dt;
        if(queued>0&&spawnTimer<=0)
        {
            var body=Make(PrimitiveType.Sphere,"Raider",route[0],new Vector3(.62f,.62f,.62f),new Color(.65f,.17f,.16f));
            enemies.Add(new Enemy{Body=body,Health=1+wave*.65f,Speed=1.5f+wave*.25f,Segment=0});
            queued--;spawnTimer=Mathf.Max(.48f,.95f-wave*.06f);
        }
        for(int i=enemies.Count-1;i>=0;i--)
        {
            Enemy enemy=enemies[i];
            Vector3 target=route[enemy.Segment+1];
            enemy.Body.position=Vector3.MoveTowards(enemy.Body.position,target,enemy.Speed*dt);
            if(Vector3.Distance(enemy.Body.position,target)<.01f)
            {
                enemy.Segment++;
                if(enemy.Segment==route.Length-1)
                {
                    Destroy(enemy.Body.gameObject);enemies.RemoveAt(i);
                    health=Mathf.Max(0,health-10);
                }
            }
        }
        if(health<=0) { lost=true;active=false;return; }
        foreach(Pad pad in pads)
        {
            Turret tower=pad.Tower;
            if(tower==null) continue;
            tower.Cooldown=Mathf.Max(0,tower.Cooldown-dt);
            if(tower.Cooldown>0) continue;
            float range=3.1f+tower.Level*.55f;
            Enemy target=null;
            float nearest=range;
            foreach(Enemy enemy in enemies)
            {
                float distance=Vector3.Distance(tower.Body.position,enemy.Body.position);
                if(distance<nearest) { nearest=distance;target=enemy; }
            }
            if(target==null) continue;
            Vector3 targetPos=target.Body.position;
            Vector3 heading=targetPos-tower.Head.position;heading.y=0;
            if(heading.sqrMagnitude>.001f) tower.Head.rotation=Quaternion.LookRotation(heading);
            Shoot(tower.Head.position,targetPos);
            tower.Cooldown=.85f/tower.Level;
            target.Health-=tower.Level;
            if(target.Health<=0)
            {
                Destroy(target.Body.gameObject);
                enemies.Remove(target);credits+=8;
            }
        }
        if(queued==0&&enemies.Count==0)
        {
            active=false;credits+=35;
            if(wave==LastWave) won=true;
        }
    }

    private void Shoot(Vector3 start,Vector3 end)
    {
        if(beam==null) return;
        var obj=new GameObject("Laser trace");obj.transform.SetParent(transform);
        var line=obj.AddComponent<LineRenderer>();line.sharedMaterial=beam;line.positionCount=2;
        line.SetPosition(0,start);line.SetPosition(1,end);line.startWidth=.065f;line.endWidth=.02f;
        shots.Add(new Shot{Line=line,Life=.12f});
    }

    private void TickShots(float dt)
    {
        for(int i=shots.Count-1;i>=0;i--)
        {
            shots[i].Life-=dt;
            if(shots[i].Life>0) continue;
            Destroy(shots[i].Line.gameObject);shots.RemoveAt(i);
        }
    }

    private void OnGUI()
    {
        float scale=Mathf.Min(Screen.width/1100f,Screen.height/700f);
        GUI.matrix=Matrix4x4.Scale(Vector3.one*scale);
        float w=Screen.width/scale,h=Screen.height/scale;
        var title=new GUIStyle(GUI.skin.label){fontSize=26,fontStyle=FontStyle.Bold};
        title.normal.textColor=new Color(1,.84f,.62f);
        var info=new GUIStyle(GUI.skin.label){fontSize=17};info.normal.textColor=Color.white;
        var marker=new GUIStyle(GUI.skin.box){fontSize=15,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
        for(int i=0;i<pads.Count;i++)
        {
            Vector3 screen=overhead.WorldToScreenPoint(locations[i]+Vector3.up*.85f);
            if(screen.z<=0) continue;
            GUI.backgroundColor=i==selected?copper:steel;
            GUI.Box(new Rect(screen.x/scale-14,(Screen.height-screen.y)/scale-14,28,28),$"{i+1}",marker);
        }
        GUI.backgroundColor=Color.white;
        GUI.Box(new Rect(14,14,w-28,86),"");
        GUI.Label(new Rect(30,20,400,40),"ORBITAL OUTPOST",title);
        GUI.Label(new Rect(30,59,560,30),$"Wave {wave}/{LastWave}    Credits {credits}    Reactor {health}%",info);
        GUI.Label(new Rect(w-300,24,270,28),active?$"Incoming: {queued+enemies.Count}":won?"Mission complete":"Build phase",info);
        if(!active&&!won&&!lost&&GUI.Button(new Rect(w-270,56,240,32),"Launch next wave [Space]")) BeginWave();

        GUI.Box(new Rect(14,h-104,w-28,90),"");
        for(int i=0;i<pads.Count;i++)
        {
            bool built=pads[i].Tower!=null;
            if(i==selected) GUI.backgroundColor=copper;
            if(GUI.Button(new Rect(26+i*64,h-92,60,36),built?$"{i+1}: L{pads[i].Tower.Level}":$"{i+1}: +")) selected=i;
            GUI.backgroundColor=Color.white;
        }
        if(selected>=0)
        {
            Turret turret=pads[selected].Tower;
            if(turret==null)
            {
                GUI.enabled=credits>=TowerCost&&!won&&!lost;
                if(GUI.Button(new Rect(490,h-91,185,36),"Build 50 [B]")) Build();
            }
            else
            {
                GUI.enabled=turret.Level<3&&credits>=UpgradePrice(turret)&&!won&&!lost;
                if(GUI.Button(new Rect(490,h-91,185,36),turret.Level==3?"Max level":$"Upgrade {UpgradePrice(turret)} [U]")) Upgrade();
            }
            GUI.enabled=true;
        }
        GUI.Label(new Rect(26,h-49,1000,27),"Click a build pad or press 1–7   •   B build   •   U upgrade   •   Space launch wave   •   R restart",info);
        if(won||lost)
        {
            GUI.Box(new Rect(w*.5f-180,h*.5f-75,360,150),"");
            GUI.Label(new Rect(w*.5f-155,h*.5f-55,330,45),won?"Outpost secured":"Reactor destroyed",title);
            if(GUI.Button(new Rect(w*.5f-135,h*.5f+10,270,38),"Play again [R]")) { gameObject.SetActive(false);Destroy(gameObject);Boot(); }
        }
    }

    private void OnDestroy()
    {
        foreach(Material material in materials.Values) Destroy(material);
        if(beam!=null) Destroy(beam);
    }
}
