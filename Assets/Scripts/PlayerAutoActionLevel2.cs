using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Auto-eksekusi aksi fisik untuk Level 2. Dipanggil PseudoCodeChecker begitu
// satu pasang IF-AKSI dikonfirmasi benar — karakter otomatis jalan & berinteraksi,
// menggantikan gerak manual WASD/E.
//
// Referensi di bawah WAJIB di-assign lewat Inspector (drag GameObject counter terkait
// dari scene Level2). Butuh NavMeshAgent + komponen AutoPlayer di Player, dan NavMesh
// yang sudah di-bake untuk lantai Level2 (sama seperti setup di Level3).
public class PlayerAutoActionLevel2 : MonoBehaviour
{
    public static PlayerAutoActionLevel2 Instance { get; private set; }

    [Header("Lemari per bahan")]
    [SerializeField] private Transform containerDaging;
    [SerializeField] private Transform containerTomat;
    [SerializeField] private Transform containerKol;
    [SerializeField] private Transform containerKeju;
    [SerializeField] private Transform containerRoti;

    [Header("Stasiun")]
    [SerializeField] private Transform cuttingCounter;
    [SerializeField] private Transform stoveCounter;
    [SerializeField] private Transform platesCounter;
    [SerializeField] private Transform deliveryCounter;

    [Header("Semua Clear Counter kosong (tempat parkir sementara bahan)")]
    [SerializeField] private ClearCounter[] clearCounters;

    private void Awake() => Instance = this;

    public void ExecuteAksi(string aksi)
    {
        StartCoroutine(DoAksi(aksi));
    }

    private IEnumerator DoAksi(string aksi)
    {
        Player.Instance.canMove = false;

        if (aksi == "ambil piring")
        {
            yield return MoveAndInteract(platesCounter);
        }
        else if (aksi.StartsWith("ambil "))
        {
            string bahan = aksi.Substring("ambil ".Length).Trim();
            yield return MoveAndInteract(GetContainer(bahan));
        }
        else if (aksi.StartsWith("potong "))
        {
            yield return MoveAndInteract(cuttingCounter); // taruh bahan mentah
            yield return new WaitForSeconds(0.1f);
            yield return DoCutting();
            yield return MoveAndInteract(cuttingCounter); // ambil hasil potongan
        }
        else if (aksi.StartsWith("panggang "))
        {
            yield return MoveAndInteract(stoveCounter); // taruh bahan mentah
            yield return WaitUntilFried();
            yield return MoveAndInteract(stoveCounter); // ambil hasil panggang
        }
        else if (aksi == "simpan di counter")
        {
            yield return MoveAndInteract(GetEmptyClearCounter());
        }
        else if (aksi == "simpan bahan di piring")
        {
            IReadOnlyList<string> bahanOrder = PseudoCodeChecker.Instance.GetBahanOrder();
            foreach (string bahan in bahanOrder)
                yield return MoveAndInteract(GetCounterWithBahan(bahan));
        }
        else if (aksi == "berikan ke pelanggan")
        {
            yield return MoveAndInteract(deliveryCounter);
        }
        else
        {
            Debug.LogWarning($"[PlayerAutoActionLevel2] Aksi tidak dikenal: '{aksi}'");
        }
    }

    // ── Cari target ───────────────────────────────────────────────

    private Transform GetContainer(string bahan) => bahan switch
    {
        "daging" => containerDaging,
        "tomat"  => containerTomat,
        "kol"    => containerKol,
        "keju"   => containerKeju,
        "roti"   => containerRoti,
        _        => null
    };

    private Transform GetEmptyClearCounter()
    {
        Transform closest = null;
        float minDist = float.MaxValue;
        foreach (ClearCounter counter in clearCounters)
        {
            if (!counter.HasKitchenObject())
            {
                float dist = Vector3.Distance(transform.position, counter.transform.position);
                if (dist < minDist) { minDist = dist; closest = counter.transform; }
            }
        }
        return closest != null ? closest : (clearCounters.Length > 0 ? clearCounters[0].transform : null);
    }

    private Transform GetCounterWithBahan(string bahan)
    {
        string soKeyword = bahan switch
        {
            "daging" => "meatpatty",
            "tomat"  => "tomato",
            "kol"    => "cabbage",
            "keju"   => "cheese",
            "roti"   => "bread",
            _        => bahan
        };

        foreach (ClearCounter counter in clearCounters)
        {
            if (counter.HasKitchenObject())
            {
                string soName = counter.GetKitchenObject().GetKitchenObjectSO().name.ToLower();
                if (soName.Contains(soKeyword)) return counter.transform;
            }
        }

        Debug.LogWarning($"[PlayerAutoActionLevel2] Tidak ketemu counter dengan bahan '{bahan}'.");
        return null;
    }

    private bool IsCuttingDone()
    {
        CuttingCounter cutter = cuttingCounter != null ? cuttingCounter.GetComponent<CuttingCounter>() : null;
        if (cutter == null || !cutter.HasKitchenObject()) return false;
        string soName = cutter.GetKitchenObject().GetKitchenObjectSO().name.ToLower();
        return soName.Contains("slice") || soName.Contains("chopped") || soName.Contains("cut");
    }

    private IEnumerator DoCutting(int maxAttempts = 15)
    {
        BaseCounter cutting = cuttingCounter != null ? cuttingCounter.GetComponent<BaseCounter>() : null;
        if (cutting == null) yield break;

        int attempts = 0;
        while (!IsCuttingDone() && attempts < maxAttempts)
        {
            Player.Instance.ForceInteractAlternate(cutting);
            yield return new WaitForSeconds(0.4f);
            attempts++;
        }
    }

    private IEnumerator WaitUntilFried(float timeout = 60f)
    {
        StoveCounter stove = stoveCounter != null ? stoveCounter.GetComponent<StoveCounter>() : null;
        float elapsed = 0f;
        while (stove != null && !stove.IsFried() && elapsed < timeout)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }
    }

    // ── Gerak + interaksi ──────────────────────────────────────────

    private IEnumerator MoveAndInteract(Transform target)
    {
        if (target == null)
        {
            Debug.LogWarning("[PlayerAutoActionLevel2] Target null — cek referensi di Inspector.");
            yield break;
        }

        AutoPlayer.Instance.MoveTo(target.position);
        yield return null; // beri satu frame agar NavMeshAgent mulai hitung path

        float timeout = 8f;
        float elapsed = 0f;
        while (AutoPlayer.Instance.isMoving && elapsed < timeout)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }
        AutoPlayer.Instance.Stop();

        Vector3 dir = (target.position - transform.position).normalized;
        dir.y = 0;
        if (dir != Vector3.zero) transform.forward = dir;

        yield return new WaitForSeconds(0.1f);

        BaseCounter counter = target.GetComponent<BaseCounter>();
        if (counter != null)
            Player.Instance.ForceInteract(counter);

        yield return new WaitForSeconds(0.1f);
    }
}
