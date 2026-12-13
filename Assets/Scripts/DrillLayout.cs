// Đặt file này trong thư mục Assets/Scripts
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.InputSystem.EnhancedTouch;
using Touch = UnityEngine.InputSystem.EnhancedTouch.Touch;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

[System.Serializable]
public class LayoutItem
{
    public string name;
    public GameObject prefab;
    [Tooltip("x = sang phải, y = về phía trước (mét), tính từ điểm xuất phát")]
    public Vector2 offset;
    [Tooltip("Bán kính trigger (m), dùng ở tuần sau")]
    public float radius;
}

public class DrillLayout : MonoBehaviour
{
    [SerializeField] ARRaycastManager raycastManager;
    [SerializeField] Camera arCamera;
    [Tooltip("1 = đúng kích thước 6 x 5 m; 0.5 = thu nhỏ cho phòng nhỏ")]
    [SerializeField, Range(0.3f, 1f)] float layoutScale = 1f;
    [Tooltip("Chỉ nhận mặt sàn (mặt phẳng nằm ngang thấp nhất), bỏ qua tường, tủ, mặt bàn")]
    [SerializeField] bool floorOnly = true;
    [SerializeField] List<LayoutItem> items = new List<LayoutItem>();

    readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();
    readonly List<GameObject> spawned = new List<GameObject>();

    public bool IsPlaced { get; private set; }
    public Pose StartPose { get; private set; }
    public float LayoutScale => layoutScale;
    public IReadOnlyList<LayoutItem> Items => items;

    void OnEnable()  => EnhancedTouchSupport.Enable();
    void OnDisable() => EnhancedTouchSupport.Disable();

    void Update()
    {
        if (IsPlaced || Touch.activeTouches.Count == 0) return;
        if (raycastManager == null || arCamera == null) return;

        var touch = Touch.activeTouches[0];
        if (touch.phase != TouchPhase.Began) return;

        // Bỏ qua nếu chạm trúng nút/UI trên màn hình
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject(touch.touchId))
            return;

        if (!raycastManager.Raycast(touch.screenPosition, hits, TrackableType.PlaneWithinPolygon))
            return;

        // Chọn điểm chạm: mặt phẳng nằm ngang (pháp tuyến hướng lên) thấp nhất = sàn nhà
        int best = -1;
        for (int i = 0; i < hits.Count; i++)
        {
            bool horizontal = Vector3.Dot(hits[i].pose.up, Vector3.up) > 0.9f;
            if (floorOnly && !horizontal) continue;
            if (best < 0 || hits[i].pose.position.y < hits[best].pose.position.y) best = i;
        }
        if (best < 0)
        {
            Debug.Log("[DrillLayout] Tap was not on the floor; tap on the dotted floor area.");
            return;
        }

        // "Phía trước" = hướng camera đang nhìn, chiếu xuống mặt sàn
        Vector3 forward = arCamera.transform.forward;
        forward.y = 0f;
        if (forward.sqrMagnitude < 0.001f) forward = Vector3.forward;

        Place(new Pose(hits[best].pose.position, Quaternion.LookRotation(forward.normalized, Vector3.up)));
    }

    void Place(Pose start)
    {
        StartPose = start;
        foreach (var item in items)
        {
            if (item.prefab == null) continue;
            Vector3 local = new Vector3(item.offset.x, 0f, item.offset.y) * layoutScale;
            Vector3 pos = start.position + start.rotation * local;
            GameObject go = Instantiate(item.prefab, pos, start.rotation);
            go.name = item.name;
            spawned.Add(go);
        }
        IsPlaced = true;
        Debug.Log($"[DrillLayout] Placed {spawned.Count} objects at {start.position}");
    }

    public void ResetLayout()
    {
        foreach (var go in spawned) Destroy(go);
        spawned.Clear();
        IsPlaced = false;
    }
}
