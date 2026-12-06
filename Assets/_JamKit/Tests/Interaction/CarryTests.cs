using NUnit.Framework;
using UnityEngine;

public sealed class CarryTests
{
    private static Carryable MakeCarryable(string key, float mass = 2f)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.AddComponent<Rigidbody>().mass = mass;
        var c = go.AddComponent<Carryable>();
        c.key = key;
        return c;
    }

    private static Socket MakeSocket(string accept, Vector3 at)
    {
        var s = new GameObject("Socket").AddComponent<Socket>();
        s.acceptKey = accept;
        s.transform.position = at;
        return s;
    }

    [Test]
    public void Socket_AcceptsByKey_IgnoringCase_EmptyAcceptsAll()
    {
        Carryable battery = MakeCarryable("Pil");
        Socket strict = MakeSocket("pil", Vector3.zero);
        Socket any = MakeSocket("", Vector3.zero);
        Socket other = MakeSocket("Kafatasi", Vector3.zero);
        try
        {
            Assert.IsTrue(strict.Accepts(battery));
            Assert.IsTrue(any.Accepts(battery));
            Assert.IsFalse(other.Accepts(battery));
            Assert.IsFalse(strict.Accepts(null));
        }
        finally
        {
            Object.DestroyImmediate(battery.gameObject);
            Object.DestroyImmediate(strict.gameObject);
            Object.DestroyImmediate(any.gameObject);
            Object.DestroyImmediate(other.gameObject);
        }
    }

    [Test]
    public void Socket_InsertAndRemove_FireEventsAndLockBody()
    {
        Carryable battery = MakeCarryable("Pil");
        Socket socket = MakeSocket("Pil", new Vector3(1f, 2f, 3f));
        int filled = 0, emptied = 0;
        socket.onFilled.AddListener(() => filled++);
        socket.onEmptied.AddListener(() => emptied++);
        try
        {
            socket.Insert(battery);
            Assert.IsTrue(socket.Filled);
            Assert.AreSame(socket, battery.Socket);
            Assert.IsTrue(battery.Body.isKinematic);
            Assert.IsFalse(socket.Accepts(MakeCarryable("Pil")), "a full socket takes nothing more");
            socket.Insert(battery);
            Assert.AreEqual(1, filled);

            socket.Remove(battery);
            Assert.IsFalse(socket.Filled);
            Assert.IsNull(battery.Socket);
            Assert.IsFalse(battery.Body.isKinematic);
            Assert.AreEqual(1, emptied);
        }
        finally
        {
            foreach (Carryable c in Object.FindObjectsByType<Carryable>(FindObjectsSortMode.None)) Object.DestroyImmediate(c.gameObject);
            Object.DestroyImmediate(socket.gameObject);
        }
    }

    [Test]
    public void Nearest_PrefersSocketThatAccepts()
    {
        Carryable battery = MakeCarryable("Pil");
        Socket wrongButCloser = MakeSocket("Kafatasi", new Vector3(0.1f, 0f, 0f));
        Socket right = MakeSocket("Pil", new Vector3(0.4f, 0f, 0f));
        Socket far = MakeSocket("Pil", new Vector3(5f, 0f, 0f));
        Socket.All.AddRange(new[] { wrongButCloser, right, far });
        try
        {
            Assert.AreSame(right, Socket.Nearest(battery, Vector3.zero, 0.6f));
            Socket.All.Remove(right);
            Assert.AreSame(wrongButCloser, Socket.Nearest(battery, Vector3.zero, 0.6f), "a refusing socket is still reported for the prompt");
            Assert.IsNull(Socket.Nearest(battery, new Vector3(20f, 0f, 0f), 0.6f));
        }
        finally
        {
            Socket.All.Clear();
            Object.DestroyImmediate(battery.gameObject);
            Object.DestroyImmediate(wrongButCloser.gameObject);
            Object.DestroyImmediate(right.gameObject);
            Object.DestroyImmediate(far.gameObject);
        }
    }

    [Test]
    public void Carrier_CanCarry_ByMass()
    {
        var player = new GameObject("Player");
        player.AddComponent<CharacterController>();
        var carrier = player.AddComponent<Carrier>();
        carrier.maxMass = 40f;
        Carryable light = MakeCarryable("", 25f);
        Carryable heavy = MakeCarryable("", 80f);
        try
        {
            Assert.IsTrue(carrier.CanCarry(light));
            Assert.IsFalse(carrier.CanCarry(heavy));
            Assert.IsFalse(carrier.CanCarry(null));
        }
        finally
        {
            Object.DestroyImmediate(player);
            Object.DestroyImmediate(light.gameObject);
            Object.DestroyImmediate(heavy.gameObject);
        }
    }
}
