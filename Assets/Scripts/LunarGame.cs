using System.Collections.Generic;
using UnityEngine;

public class LunarGame : MonoBehaviour {
  const int N = 257; const float SIZE = 320f, STEP = SIZE / (N - 1);
  [RuntimeInitializeOnLoadMethod] static void Boot() { new GameObject("Game").AddComponent<LunarGame>(); }

  Mesh ground; Vector3[] verts; MeshCollider groundCol; Material baseMat;
  Rigidbody rover; WheelCollider[] wc = new WheelCollider[6]; Transform[] wv = new Transform[6]; TrailRenderer[] trails = new TrailRenderer[2];
  Transform astro, panel, antenna; Transform[] limbs = new Transform[4]; CharacterController cc;
  Camera cam; Light lamp; AudioSource audioSrc;
  bool onFoot; int camMode, got; float hp = 100, o2 = 100, vy, phase, fix, nextMeteor = 8, hurtAt, msgUntil;
  string msg = "";
  readonly List<string> broken = new List<string>();
  readonly string[] parts = { "колесо", "фары", "панель", "антенна" };
  readonly List<Transform> samples = new List<Transform>();
  class Meteor { public Transform rock, ring; public Vector3 target; public float t; }
  readonly List<Meteor> meteors = new List<Meteor>();

  Material Mat(Color c, float metal = 0, float smooth = 0.2f) {
    var m = new Material(baseMat); m.color = c; m.SetFloat("_Metallic", metal);
    m.SetFloat("_Glossiness", smooth); m.SetFloat("_Smoothness", smooth); return m; }
  Transform Prim(PrimitiveType t, Transform parent, Vector3 pos, Vector3 scale, Material m, bool col = false) {
    var g = GameObject.CreatePrimitive(t); if (!col) DestroyImmediate(g.GetComponent<Collider>());
    g.transform.SetParent(parent, false); g.transform.localPosition = pos; g.transform.localScale = scale;
    g.GetComponent<Renderer>().sharedMaterial = m; return g.transform; }
  Transform Node(string n, Transform parent, Vector3 pos) {
    var t = new GameObject(n).transform; t.SetParent(parent, false); t.localPosition = pos; return t; }
  float H(float x, float z) { return groundCol.Raycast(new Ray(new Vector3(x, 200, z), Vector3.down), out var h, 400) ? h.point.y : 0; }

  void Start() {
    foreach (var c in FindObjectsOfType<Camera>()) Destroy(c.gameObject);
    foreach (var l in FindObjectsOfType<Light>()) Destroy(l.gameObject);
    baseMat = Resources.Load<Material>("Base");
    var p = GameObject.CreatePrimitive(PrimitiveType.Cube); if (!baseMat) baseMat = p.GetComponent<Renderer>().sharedMaterial; DestroyImmediate(p);
    Physics.gravity = new Vector3(0, -1.62f, 0);
    QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowResolution = ShadowResolution.VeryHigh;
    QualitySettings.shadowDistance = Application.isMobilePlatform ? 80 : 130; Application.targetFrameRate = 60; Screen.orientation = ScreenOrientation.LandscapeLeft; Screen.sleepTimeout = SleepTimeout.NeverSleep; QualitySettings.antiAliasing = 4;
    RenderSettings.skybox = null; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
    RenderSettings.ambientLight = new Color(.13f, .13f, .15f);
    cam = new GameObject("Cam").AddComponent<Camera>(); cam.tag = "MainCamera"; cam.gameObject.AddComponent<AudioListener>();
    cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.farClipPlane = 3000; cam.allowHDR = true; var sh = Resources.Load<Shader>("Post"); if (sh) cam.gameObject.AddComponent<PostFx>().m = new Material(sh);
    var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.intensity = 1.35f;
    sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(24, 55, 0);
    audioSrc = gameObject.AddComponent<AudioSource>();
    BuildGround(); BuildSky(); BuildBase(); BuildRover(); BuildAstronaut();
    for (int i = 0; i < 5; i++) {
      var a = i * 1.26f + Random.value; var r = Random.Range(35f, 90f); var x = Mathf.Cos(a) * r; var z = Mathf.Sin(a) * r;
      var ice = Mat(new Color(.3f, .8f, 1), .2f, .9f); ice.EnableKeyword("_EMISSION"); ice.SetColor("_EmissionColor", new Color(.1f, .5f, .8f));
      var s = Prim(PrimitiveType.Cube, null, new Vector3(x, H(x, z) + .4f, z), Vector3.one * .5f, ice);
      s.rotation = Random.rotation; samples.Add(s); }
    Say("Собери 5 образцов льда: выйди из лунохода (E) и подойди к ним");
  }

  void BuildGround() {
    verts = new Vector3[N * N]; var uv = new Vector2[N * N]; var tri = new int[(N - 1) * (N - 1) * 6];
    var craters = new Vector3[120];
    for (int i = 0; i < craters.Length; i++) craters[i] = new Vector3(Random.Range(-150f, 150f), Random.Range(2f, i < 8 ? 18f : 6f), Random.Range(-150f, 150f));
    for (int z = 0, k = 0; z < N; z++) for (int x = 0; x < N; x++, k++) {
      float wx = x * STEP - SIZE / 2, wz = z * STEP - SIZE / 2, d = new Vector2(wx, wz).magnitude;
      float h = Mathf.PerlinNoise(wx * .03f + 9, wz * .03f + 9) * 1.6f;
      foreach (var c in craters) h += Crater(wx - c.x, wz - c.z, c.y, .1f);
      h *= Mathf.Clamp01((d - 14) / 20);
      float m = Mathf.Clamp01((d - 105) / 50);
      h += m * (Mathf.Pow(Mathf.PerlinNoise(wx * .022f + 3, wz * .022f + 7), 2) * 55 + Mathf.PerlinNoise(wx * .1f, wz * .1f) * 3);
      verts[k] = new Vector3(wx, h, wz); uv[k] = new Vector2(wx, wz) / 20f; }
    for (int z = 0, t = 0; z < N - 1; z++) for (int x = 0; x < N - 1; x++) {
      int a = z * N + x; foreach (var v in new[] { a, a + N, a + 1, a + 1, a + N, a + N + 1 }) tri[t++] = v; }
    ground = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
    ground.vertices = verts; ground.uv = uv; ground.triangles = tri; ground.RecalculateNormals(); ground.RecalculateTangents();
    var go = new GameObject("Ground"); go.AddComponent<MeshFilter>().sharedMesh = ground;
    var mat = Mat(Color.white, 0, .05f); go.AddComponent<MeshRenderer>().sharedMaterial = mat;
    groundCol = go.AddComponent<MeshCollider>(); groundCol.sharedMesh = ground;
    const int T = 1024; var hm = new float[T * T];
    for (int i = 0; i < hm.Length; i++) hm[i] = Random.value * .25f;
    for (int c = 0; c < 800; c++) {
      int cx = Random.Range(0, T), cz = Random.Range(0, T); float r = 2 + 30 * Mathf.Pow(Random.value, 5); int e = (int)(r * 1.6f) + 1;
      for (int y = -e; y <= e; y++) for (int x = -e; x <= e; x++) hm[((cz + y) & (T - 1)) * T + ((cx + x) & (T - 1))] += Crater(x, y, r, .25f); }
    var al = new Texture2D(T, T); var nm = new Texture2D(T, T, TextureFormat.RGBA32, true, true);
    var ac = new Color[T * T]; var nc = new Color[T * T];
    for (int y = 0; y < T; y++) for (int x = 0; x < T; x++) {
      int i = y * T + x; float g = Random.Range(.4f, .5f); ac[i] = new Color(g, g, g);
      var n = new Vector3(hm[y * T + ((x - 1) & (T - 1))] - hm[y * T + ((x + 1) & (T - 1))], hm[((y - 1) & (T - 1)) * T + x] - hm[((y + 1) & (T - 1)) * T + x], 2).normalized;
      nc[i] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1); }
    al.SetPixels(ac); al.Apply(); al.anisoLevel = 16; nm.SetPixels(nc); nm.Apply(); nm.anisoLevel = 16;
    mat.mainTexture = al; mat.EnableKeyword("_NORMALMAP"); mat.SetTexture("_BumpMap", nm);
    var rockM = Mat(new Color(.36f, .36f, .38f), 0, .05f);
    for (int i = 0; i < 350; i++) {
      float x = Random.Range(-110f, 110f), z = Random.Range(-110f, 110f); if (x * x + z * z < 500) continue;
      float s = .2f + 2.2f * Mathf.Pow(Random.value, 4);
      var rock = Prim(PrimitiveType.Sphere, null, new Vector3(x, H(x, z) + s * .15f, z), new Vector3(s, s * .7f, s * .85f), rockM);
      var mf = rock.GetComponent<MeshFilter>(); var mesh = Instantiate(mf.sharedMesh); var v = mesh.vertices;
      for (int j = 0; j < v.Length; j++) v[j] *= .65f + .7f * Mathf.PerlinNoise(v[j].x * 4 + i + v[j].z * 2, v[j].y * 4 + i);
      mesh.vertices = v; mesh.RecalculateNormals(); mf.sharedMesh = mesh;
      if (s > .8f) rock.gameObject.AddComponent<MeshCollider>().sharedMesh = mesh; }
  }

  static float Crater(float x, float y, float r, float depth) {
    float d = Mathf.Sqrt(x * x + y * y) / r; if (d > 1.7f) return 0;
    return r * ((d < 1 ? (d * d - 1) * depth : 0) + Mathf.Exp(-(d - 1) * (d - 1) * 14) * depth * .4f); }

  void BuildSky() {
    var em = Mat(Color.black); em.EnableKeyword("_EMISSION"); em.SetColor("_EmissionColor", Color.white * .8f);
    for (int i = 0; i < 350; i++) { var d = Random.onUnitSphere; d.y = Mathf.Abs(d.y); Prim(PrimitiveType.Cube, null, d * 1800, Vector3.one * Random.Range(1f, 2.5f), em); }
    var tex = Resources.Load<Texture2D>("earth"); var e = Mat(Color.white, 0, .3f); e.mainTexture = tex;
    e.EnableKeyword("_EMISSION"); e.SetTexture("_EmissionMap", tex); e.SetColor("_EmissionColor", Color.white * .25f);
    Prim(PrimitiveType.Sphere, null, new Vector3(-140, 260, 900), Vector3.one * 130, e).rotation = Quaternion.Euler(0, 100, 15);
  }

  void BuildBase() {
    Material white = Mat(new Color(.85f, .86f, .88f), .2f, .45f), gold = Mat(new Color(.9f, .65f, .2f), .9f, .6f), blue = Mat(new Color(.05f, .1f, .35f), .7f, .85f);
    for (int i = 0; i < 3; i++) {
      var pos = new Vector3(-10 + i * 8, 1.8f, -10);
      Prim(PrimitiveType.Capsule, null, pos, new Vector3(3.4f, 3.4f, 3.4f), white, true).rotation = Quaternion.Euler(0, 0, 90);
      for (int k = -1; k <= 1; k += 2) Prim(PrimitiveType.Cylinder, null, pos + Vector3.right * k * 1.6f, new Vector3(3.55f, .12f, 3.55f), gold).rotation = Quaternion.Euler(0, 0, 90); }
    for (int i = 0; i < 10; i++) { var x = -22 + i * 4.8f; Prim(PrimitiveType.Cylinder, null, new Vector3(x, 1.5f, -20), new Vector3(.2f, 1.5f, .2f), white); Prim(PrimitiveType.Cube, null, new Vector3(x, 4, -20), new Vector3(3.6f, 2.6f, .1f), blue, true).rotation = Quaternion.Euler(-20, 0, 0); }
    var lm = Resources.Load<GameObject>("lm/lm");
    if (lm) Instantiate(lm, new Vector3(16, H(16, 12), 12), Quaternion.identity).transform.localScale = Vector3.one * 1.4f;
  }

  void BuildRover() {
    Material white = Mat(new Color(.86f, .87f, .9f), .25f, .5f), dark = Mat(new Color(.07f, .07f, .08f), .1f, .15f), glass = Mat(new Color(.03f, .05f, .08f), .9f, .95f), gold = Mat(new Color(.9f, .65f, .2f), .9f, .6f), metal = Mat(new Color(.5f, .52f, .56f), .8f, .5f);
    var go = new GameObject("Rover"); go.transform.position = new Vector3(0, 2, 4);
    rover = go.AddComponent<Rigidbody>(); rover.mass = 1500; var t = go.transform;
    var box = go.AddComponent<BoxCollider>(); box.center = new Vector3(0, 1, 0); box.size = new Vector3(2.4f, 1.6f, 5);
    rover.centerOfMass = new Vector3(0, .1f, 0);
    Prim(PrimitiveType.Cube, t, new Vector3(0, 1.25f, -.6f), new Vector3(2.3f, 1.5f, 3.4f), white);
    Prim(PrimitiveType.Cube, t, new Vector3(0, 1.3f, 1.75f), new Vector3(2.2f, 1.6f, 1.3f), white);
    Prim(PrimitiveType.Cube, t, new Vector3(0, 1.65f, 2.42f), new Vector3(2, .75f, .08f), glass);
    Prim(PrimitiveType.Cube, t, new Vector3(0, .45f, 0), new Vector3(1.5f, .25f, 4.8f), dark);
    Prim(PrimitiveType.Cylinder, t, new Vector3(0, 1.3f, -2.33f), new Vector3(1.3f, .07f, 1.3f), metal).localRotation = Quaternion.Euler(90, 0, 0);
    for (int s = -1; s <= 1; s += 2) for (int k = 0; k < 2; k++)
      Prim(PrimitiveType.Capsule, t, new Vector3(s * 1.28f, 1 + k * .34f, 0), new Vector3(.3f, .55f, .3f), gold).localRotation = Quaternion.Euler(90, 0, 0);
    panel = Prim(PrimitiveType.Cube, t, new Vector3(0, 2.15f, -.8f), new Vector3(2, .06f, 2.2f), Mat(new Color(.04f, .09f, .35f), .7f, .9f));
    antenna = Prim(PrimitiveType.Cylinder, t, new Vector3(-.8f, 3, -2), new Vector3(.05f, 1, .05f), metal);
    lamp = Node("Lamp", t, new Vector3(0, 2.3f, 2.5f)).gameObject.AddComponent<Light>();
    lamp.type = LightType.Spot; lamp.range = 45; lamp.spotAngle = 70; lamp.intensity = 2; lamp.transform.localRotation = Quaternion.Euler(12, 0, 0);
    for (int i = 0; i < 2; i++) {
      var tr = trails[i] = Node("Track", null, Vector3.zero).gameObject.AddComponent<TrailRenderer>();
      tr.sharedMaterial = Mat(new Color(.17f, .17f, .18f), 0, 0); tr.time = 60; tr.widthMultiplier = .5f; tr.minVertexDistance = .4f;
      tr.alignment = LineAlignment.TransformZ; tr.transform.rotation = Quaternion.Euler(90, 0, 0); tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
    for (int i = 0; i < 6; i++) {
      var pos = new Vector3(i < 3 ? -1.4f : 1.4f, .6f, 1.8f - (i % 3) * 1.8f);
      var w = Node("WC", t, pos).gameObject.AddComponent<WheelCollider>(); wc[i] = w;
      w.radius = .6f; w.mass = 30; w.suspensionDistance = .4f; w.forceAppPointDistance = .2f;
      w.suspensionSpring = new JointSpring { spring = 5000, damper = 1600, targetPosition = .5f };
      wv[i] = Node("Wheel", t, pos);
      var r = Node("R", wv[i], Vector3.zero); r.localRotation = Quaternion.Euler(0, 0, 90);
      Prim(PrimitiveType.Cylinder, r, Vector3.zero, new Vector3(1.15f, .24f, 1.15f), dark);
      Prim(PrimitiveType.Cylinder, r, Vector3.zero, new Vector3(.75f, .26f, .75f), metal);
      for (int k = 0; k < 18; k++) { var q = Quaternion.Euler(k * 20, 0, 0); Prim(PrimitiveType.Cube, wv[i], q * Vector3.up * .58f, new Vector3(.52f, .09f, .1f), dark).localRotation = q;
        if (k % 3 == 0) Prim(PrimitiveType.Cube, wv[i], q * Vector3.up * .18f + Vector3.right * Mathf.Sign(pos.x) * .27f, new Vector3(.03f, .36f, .06f), white).localRotation = q; } }
  }

  void BuildAstronaut() {
    astro = Node("Astronaut", null, Vector3.zero);
    cc = astro.gameObject.AddComponent<CharacterController>(); cc.height = 1.9f; cc.radius = .4f; cc.center = new Vector3(0, .95f, 0);
    var names = new[] { "body", "legA", "legB", "armA", "armB" };
    var pivots = new[] { Vector3.zero, new Vector3(.154f, .694f, 0), new Vector3(-.154f, .694f, 0), new Vector3(.358f, 1.385f, 0), new Vector3(-.358f, 1.385f, 0) };
    for (int i = 0; i < 5; i++) {
      var pivot = Node(names[i], astro, pivots[i]); if (i > 0) limbs[i - 1] = pivot;
      for (int g = 0; g < 2; g++) { var m = Resources.Load<GameObject>(names[i] + g + "/" + names[i] + g); if (m) Instantiate(m, pivot, false); } }
    astro.gameObject.SetActive(false);
  }

  void Sound(float freq, float len, float noise) {
    int n = (int)(22050 * len); var d = new float[n]; float low = 0;
    for (int i = 0; i < n; i++) { low = Mathf.Lerp(low, Random.Range(-1f, 1f), .08f); d[i] = Mathf.Lerp(Mathf.Sin(i * freq * 6.283f / 22050), low * 3, noise) * (1 - (float)i / n) * .35f; }
    var c = AudioClip.Create("s", n, 1, 22050, false); c.SetData(d, 0); audioSrc.PlayOneShot(c); Destroy(c, len + 1); }
  void Say(string s) { msg = s; msgUntil = Time.time + 5; }

  void Damage() {
    if (Time.time < hurtAt) return; hurtAt = Time.time + 6; Sound(80, .7f, .8f);
    var left = new List<string>(parts); left.RemoveAll(broken.Contains); if (left.Count == 0) return;
    var p = left[Random.Range(0, left.Count)]; broken.Add(p); Say("Поломка: " + p + ". Выйди и постой у лунохода"); }
  void Hurt(float n) { hp -= n; if (hp > 0) return; hp = o2 = 100; onFoot = false; astro.gameObject.SetActive(false); Say("Скафандр отказал. Дрон вернул тебя в луноход"); }

  float lastSpeed; bool exitPressed, camPressed, jumpPressed;
  void Update() {
    if (Input.GetKeyDown(KeyCode.E)) exitPressed = true;
    if (Input.GetKeyDown(KeyCode.C)) camPressed = true;
    if (Input.GetKeyDown(KeyCode.Space)) jumpPressed = true;
    if (camPressed) camMode = (camMode + 1) % 3;
    if (exitPressed) Toggle();
    float move = Input.GetAxisRaw("Vertical") + (Held(1) ? 1 : 0) - (Held(2) ? 1 : 0);
    float turn = Input.GetAxisRaw("Horizontal") + (Held(4) ? 1 : 0) - (Held(3) ? 1 : 0);
    if (onFoot) Walk(move, turn); Drive(onFoot ? 0 : move, onFoot ? 0 : turn);
    Meteors(); Survive(); jumpPressed = exitPressed = camPressed = false;
  }

  void Toggle() {
    var t = rover.transform;
    if (!onFoot) {
      if (rover.GetPointVelocity(rover.worldCenterOfMass).magnitude > 1) { Say("Сначала остановись"); return; }
      var p = t.position - t.right * 3; p.y = H(p.x, p.z) + .1f;
      cc.enabled = false; astro.position = p; astro.rotation = Quaternion.Euler(0, t.eulerAngles.y, 0); astro.gameObject.SetActive(true); cc.enabled = true;
    } else {
      if (Vector3.Distance(astro.position, t.position) > 5) { Say("Подойди ближе к луноходу"); return; }
      astro.gameObject.SetActive(false);
    }
    onFoot = !onFoot; Sound(200, .8f, 1);
  }

  void Drive(float move, float turn) {
    var t = rover.transform; float speed = Vector3.Dot(rover.GetPointVelocity(rover.worldCenterOfMass), t.forward);
    if (Mathf.Abs(speed - lastSpeed) > 3) Damage(); lastSpeed = speed;
    for (int i = 0; i < 6; i++) {
      var w = wc[i]; bool bad = broken.Contains("колесо") && i == 1;
      w.motorTorque = !bad && Mathf.Abs(speed) < 8 ? move * 210 : 0;
      w.brakeTorque = onFoot ? 900 : move == 0 ? 60 : move * speed < -.5f ? 450 : 0;
      w.steerAngle = i % 3 == 0 ? turn * 28 : i % 3 == 2 ? -turn * 18 : 0;
      w.GetWorldPose(out var pos, out var rot); wv[i].position = pos; wv[i].rotation = rot * Quaternion.Euler(0, 0, bad ? 22 : 0); }
    for (int i = 0; i < 2; i++) { bool on = wc[i == 0 ? 2 : 5].GetGroundHit(out var hit); if (on) trails[i].transform.position = hit.point + Vector3.up * .04f; trails[i].emitting = on; }
    if (t.up.y < .2f && move != 0) { t.position += Vector3.up * 2; t.rotation = Quaternion.Euler(0, t.eulerAngles.y, 0); }
    lamp.enabled = !broken.Contains("фары");
    panel.localRotation = Quaternion.Euler(broken.Contains("панель") ? -50 : 0, 0, 0);
    antenna.localRotation = Quaternion.Euler(0, 0, broken.Contains("антенна") ? 75 : 0);
  }

  void Walk(float move, float turn) {
    astro.Rotate(0, turn * 120 * Time.deltaTime, 0);
    bool g = cc.isGrounded;
    if (g) { if (vy < -3.3f) { Hurt((-vy - 3) * 30); if (!onFoot) return; } if (vy < -.6f) Sound(90, .12f, 1); vy = jumpPressed || Held(5) ? 2.4f : move != 0 ? .7f : -.3f; }
    vy -= 1.62f * Time.deltaTime;
    cc.Move((astro.forward * move * 2.2f + Vector3.up * vy) * Time.deltaTime);
    phase += Mathf.Abs(move) * Time.deltaTime * 5; float s = move != 0 ? Mathf.Sin(phase) * 35 : 0;
    limbs[0].localRotation = Quaternion.Euler(s, 0, 0); limbs[1].localRotation = Quaternion.Euler(-s, 0, 0);
    limbs[2].localRotation = Quaternion.Euler(-s * .6f, 0, -62); limbs[3].localRotation = Quaternion.Euler(s * .6f, 0, 62);
    if (broken.Count > 0 && move == 0 && Vector3.Distance(astro.position, rover.position) < 4) {
      fix += Time.deltaTime; if (fix > 4) { Say("Починил: " + broken[0]); broken.RemoveAt(0); fix = 0; Sound(900, .25f, 0); } }
    else fix = 0;
  }

  void Meteors() {
    var who = onFoot ? astro.position : rover.position;
    if (Time.time > nextMeteor) {
      nextMeteor = Time.time + Random.Range(2f, 14f);
      var p = who + new Vector3(Random.Range(-25f, 25f), 0, Random.Range(-25f, 25f)); p.y = H(p.x, p.z);
      var red = Mat(new Color(1, .15f, .1f)); red.EnableKeyword("_EMISSION"); red.SetColor("_EmissionColor", Color.red);
      var ring = Node("Ring", null, p); for (int i = 0; i < 24; i++) { var q = Quaternion.Euler(0, i * 15, 0); Prim(PrimitiveType.Cube, ring, q * Vector3.forward * 2.5f + Vector3.up * .25f, new Vector3(.4f, .08f, .15f), red).localRotation = q; }
      meteors.Add(new Meteor { target = p, ring = ring, rock = Prim(PrimitiveType.Sphere, null, p + Vector3.up * 70, Vector3.one, Mat(new Color(.2f, .18f, .17f))), t = 3 });
      Sound(1100, .2f, 0); }
    for (int i = meteors.Count - 1; i >= 0; i--) {
      var m = meteors[i]; m.t -= Time.deltaTime; m.rock.position = m.target + new Vector3(m.t * 6, m.t * 23, 0);
      if (m.t > 0) continue;
      var p = m.target; Destroy(m.rock.gameObject); Destroy(m.ring.gameObject); meteors.RemoveAt(i);
      if (Vector3.Distance(p, rover.position) > 5) {
        for (int k = 0; k < verts.Length; k++) verts[k].y += Crater(verts[k].x - p.x, verts[k].z - p.z, 2.5f, .12f);
        ground.vertices = verts; ground.RecalculateNormals(); groundCol.sharedMesh = null; groundCol.sharedMesh = ground; }
      var dust = Mat(new Color(.5f, .5f, .52f));
      for (int k = 0; k < 25; k++) {
        var d = Prim(PrimitiveType.Sphere, null, p + Vector3.up * .4f, Vector3.one * Random.Range(.08f, .3f), dust, true);
        var b = d.gameObject.AddComponent<Rigidbody>(); b.AddForce(new Vector3(Random.Range(-4f, 4f), Random.Range(2f, 6f), Random.Range(-4f, 4f)), ForceMode.VelocityChange); Destroy(d.gameObject, 4); }
      Sound(50, 1, .9f);
      if (!onFoot && Vector3.Distance(p, rover.position) < 7) Damage();
      if (onFoot && Vector3.Distance(p, astro.position) < 5) Hurt(60); }
  }

  void Survive() {
    bool atBase = onFoot && new Vector2(astro.position.x, astro.position.z).magnitude < 20;
    o2 = Mathf.Clamp(o2 + Time.deltaTime * (!onFoot || atBase ? 20 : -1), 0, 100);
    if (o2 <= 0) Hurt(8 * Time.deltaTime);
    for (int i = samples.Count - 1; i >= 0; i--) {
      samples[i].Rotate(0, 40 * Time.deltaTime, 0, Space.World);
      if (onFoot && Vector3.Distance(astro.position, samples[i].position) < 1.6f) {
        Destroy(samples[i].gameObject); samples.RemoveAt(i); got++; Sound(1300, .3f, 0); Say(got == 5 ? "Все образцы собраны. Миссия выполнена!" : "Образец " + got + " из 5"); } }
  }

  void LateUpdate() {
    var t = onFoot ? astro : rover.transform;
    var fwd = Vector3.ProjectOnPlane(t.forward, Vector3.up).normalized;
    if (!onFoot && camMode == 1) { cam.transform.position = t.TransformPoint(0, 2, 2.6f); cam.transform.rotation = t.rotation; return; }
    float dist = (onFoot ? 5 : 11) * (camMode == 2 ? 2 : 1);
    var want = t.position - fwd * dist + Vector3.up * dist * .38f; want.y = Mathf.Max(want.y, H(want.x, want.z) + 1);
    cam.transform.position = Vector3.Lerp(cam.transform.position, want, 1 - Mathf.Exp(-5 * Time.deltaTime));
    cam.transform.LookAt(t.position + Vector3.up * 1.5f);
  }

  // кнопки: 1 вперёд, 2 назад, 3 влево, 4 вправо, 5 прыжок
  Rect Button(int i) {
    float w = Screen.width * 720f / Screen.height;
    var p = new[] { new Vector2(w - 145, 440), new Vector2(w - 145, 580), new Vector2(20, 580), new Vector2(160, 580), new Vector2(w - 285, 580) }[i - 1];
    return new Rect(p.x, p.y, 128, 128); }
  bool Held(int i) {
    float k = 720f / Screen.height;
    foreach (var t in Input.touches) if (Button(i).Contains(new Vector2(t.position.x, Screen.height - t.position.y) * k)) return true;
    return Input.touchCount == 0 && Input.GetMouseButton(0) && Button(i).Contains(new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y) * k); }

  void OnGUI() {
    float k = Screen.height / 720f, w = Screen.width / k; GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1)); GUI.skin.label.fontSize = 20; GUI.skin.button.fontSize = 20; GUI.skin.box.fontSize = 26;
    string hud = "Образцы " + got + "/5\nСкафандр " + Mathf.CeilToInt(hp) + "%   O₂ " + Mathf.CeilToInt(o2) + "%";
    if (broken.Count > 0) hud += "\n⚠ Сломано: " + string.Join(", ", broken) + (fix > 0 ? "  (чиню " + Mathf.CeilToInt(4 - fix) + ")" : "");
    if (!broken.Contains("антенна") && samples.Count > 0) { var me = onFoot ? astro : rover.transform; var best = samples[0]; foreach (var s in samples) if (Vector3.Distance(s.position, me.position) < Vector3.Distance(best.position, me.position)) best = s;
      var a = Vector3.SignedAngle(me.forward, best.position - me.position, Vector3.up); hud += "\nБлижайший: " + (int)Vector3.Distance(best.position, me.position) + " м " + (Mathf.Abs(a) < 20 ? "прямо" : a > 0 ? "правее" : "левее"); }
    GUI.Label(new Rect(16, 12, 600, 140), hud);
    if (Time.time < msgUntil) GUI.Label(new Rect(w / 2 - 320, 160, 640, 60), msg);
    var sym = new[] { "▲", "▼", "◀", "▶", "Прыг" }; for (int i = 1; i <= 5; i++) GUI.Box(Button(i), sym[i - 1]);
    if (GUI.Button(new Rect(w - 160, 16, 145, 55), onFoot ? "Сесть" : "Выйти")) exitPressed = true;
    if (GUI.Button(new Rect(w - 160, 82, 145, 55), "Камера")) camPressed = true;
  }
}

public class PostFx : MonoBehaviour {
  public Material m;
  void OnRenderImage(RenderTexture src, RenderTexture dst) {
    var a = RenderTexture.GetTemporary(src.width / 2, src.height / 2, 0, src.format);
    var b = RenderTexture.GetTemporary(src.width / 4, src.height / 4, 0, src.format);
    var c = RenderTexture.GetTemporary(src.width / 8, src.height / 8, 0, src.format);
    Graphics.Blit(src, a, m, 0); Graphics.Blit(a, b, m, 1); Graphics.Blit(b, c, m, 1); Graphics.Blit(c, b, m, 1);
    m.SetTexture("_Bloom", b); Graphics.Blit(src, dst, m, 2);
    RenderTexture.ReleaseTemporary(a); RenderTexture.ReleaseTemporary(b); RenderTexture.ReleaseTemporary(c);
  }
}
