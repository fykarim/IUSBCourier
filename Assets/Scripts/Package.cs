using UnityEngine;

// A package: bobs and spins while it waits, rides on the robot when picked up.
// A fragile package can break into small pieces.
public class Package : MonoBehaviour
{
    public enum PackageType { Standard, Fragile }

    public PackageType type = PackageType.Standard;
    public int points = 10;
    public string itemName = "Exam papers";

    public float bobHeight = 0.15f;
    public float bobSpeed = 2.5f;
    public float spinSpeed = 60f;
    public int debrisCount = 8;

    bool waiting = true;
    Vector3 restPosition;

    public void PlaceAt(Vector3 position)
    {
        transform.SetParent(null);
        transform.position = position;
        restPosition = position;
        waiting = true;
    }

    void Update()
    {
        if (!waiting)
            return;
        transform.position = restPosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight + bobHeight);
        transform.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
    }

    public void AttachTo(Transform carryPoint)
    {
        waiting = false;
        transform.SetParent(carryPoint);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.identity;
    }

    // The pieces ignore the robot's collider so they do not push it.
    public void Break(Collider ignoreCollider)
    {
        Renderer source = GetComponentInChildren<Renderer>();
        Vector3 center = transform.position + Vector3.up * 0.25f;
        for (int i = 0; i < debrisCount; i++)
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
            piece.name = "PackagePiece";
            piece.transform.position = center + Random.insideUnitSphere * 0.2f;
            piece.transform.rotation = Random.rotation;
            piece.transform.localScale = Vector3.one * Random.Range(0.08f, 0.16f);
            if (source != null)
                piece.GetComponent<Renderer>().sharedMaterial = source.sharedMaterial;

            Collider pieceCollider = piece.GetComponent<Collider>();
            if (ignoreCollider != null)
                Physics.IgnoreCollision(pieceCollider, ignoreCollider);

            Rigidbody body = piece.AddComponent<Rigidbody>();
            body.mass = 0.05f;
            Vector3 push = Random.insideUnitSphere * 2.5f;
            push.y = Mathf.Abs(push.y) + 2.5f;
            body.linearVelocity = push;
            Destroy(piece, 1.5f);
        }
        Destroy(gameObject);
    }
}
