
using UnityEngine;
using System.Collections;

public class PlayerAutoAction : MonoBehaviour
{
    public static PlayerAutoAction Instance { get; private set; }

    private Transform containerTomat;
    private Transform containerKol;
    private Transform containerKeju;
    private Transform containerDaging;
    private Transform containerRoti;
    private Transform cuttingCounter;
    private Transform stoveCounter;
    private ClearCounter[] clearCounters;
    private Transform platesCounter;
    private Transform deliveryCounter;

    private string bahanSaatIni = "";

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        clearCounters   = Level3Initializer.Instance.GetClearCounters();
        containerTomat  = GameObject.Find("ContainerCounter_Tomato")?.transform;
        containerKol    = GameObject.Find("ContainerCounter_Cabbage")?.transform;
        containerKeju   = GameObject.Find("ContainerCounter_CheeseBlock")?.transform;
        containerDaging = GameObject.Find("ContainerCounter_MeatPattyUncooked")?.transform;
        containerRoti   = GameObject.Find("ContainerCounter_Bread")?.transform;
        cuttingCounter  = GameObject.Find("CuttingCounter")?.transform;
        stoveCounter    = GameObject.Find("StoveCounter (1)")?.transform;
        platesCounter   = GameObject.Find("PlatesCounter")?.transform;
        deliveryCounter = GameObject.Find("DeliveryCounter")?.transform;

        Debug.Log("containerRoti: "   + containerRoti?.name   + " null? " + (containerRoti   == null));
        Debug.Log("containerDaging: " + containerDaging?.name + " null? " + (containerDaging == null));
        Debug.Log("stoveCounter: "    + stoveCounter?.name    + " null? " + (stoveCounter    == null));
        Debug.Log("cuttingCounter: "  + cuttingCounter?.name  + " null? " + (cuttingCounter  == null));
    }

    public void SetBahanSaatIni(string bahan)
    {
        bahanSaatIni = bahan;
        Debug.Log("Bahan saat ini: " + bahan);
    }

    // ─────────────────────────────────────────────
    //  HELPERS
    // ─────────────────────────────────────────────

    private Transform GetEmptyClearCounter()
    {
        Transform closest = null;
        float minDist = float.MaxValue;
        foreach (ClearCounter counter in clearCounters)
        {
            if (!counter.HasKitchenObject())
            {
                float dist = Vector3.Distance(transform.position, counter.transform.position);
                if (dist < minDist)
                {
                    minDist = dist;
                    closest = counter.transform;
                }
            }
        }
        return closest ?? clearCounters[0].transform;
    }

    private Transform GetCounterWithBahan()
    {
        string soKeyword = bahanSaatIni switch
        {
            "daging" => "meatpatty",
            "tomat"  => "tomato",
            "kol"    => "cabbage",
            "keju"   => "cheese",
            "roti"   => "bread",
            _        => bahanSaatIni
        };

        Debug.Log($"[GetCounterWithBahan] Mencari keyword '{soKeyword}' di clear counters...");

        foreach (ClearCounter counter in clearCounters)
        {
            if (counter.HasKitchenObject())
            {
                string soName = counter.GetKitchenObject().GetKitchenObjectSO().name.ToLower();
                Debug.Log($"[GetCounterWithBahan] Counter '{counter.name}' punya SO: '{soName}'");
                if (soName.Contains(soKeyword))
                {
                    Debug.Log($"[GetCounterWithBahan] Ketemu! Counter '{counter.name}'");
                    return counter.transform;
                }
            }
        }

        Debug.LogWarning($"[GetCounterWithBahan] Tidak ketemu counter dengan keyword '{soKeyword}'");
        return null;
    }

    /// <summary>
    /// Cek apakah cutting counter sudah menghasilkan bahan yang sudah dipotong.
    /// Sesuaikan keyword "sliced" / "chopped" dengan nama SO di project kamu.
    /// </summary>
    private bool IsCuttingDone()
    {
        CuttingCounter cutter = cuttingCounter?.GetComponent<CuttingCounter>();
        if (cutter == null || !cutter.HasKitchenObject()) return false;
        string soName = cutter.GetKitchenObject().GetKitchenObjectSO().name.ToLower();
        Debug.Log($"[IsCuttingDone] SO di cutter: '{soName}'");
        return soName.Contains("slice") || soName.Contains("chopped") || soName.Contains("cut");
    }

    private bool IsStoveFried()
    {
        StoveCounter stove = stoveCounter?.GetComponent<StoveCounter>();
        if (stove == null) return false;
        return stove.IsFried();
    }

    // ─────────────────────────────────────────────
    //  EXECUTE
    // ─────────────────────────────────────────────

    public void ExecuteAction(string aksi)
    {
        StartCoroutine(DoAction(aksi));
    }

    private IEnumerator DoAction(string aksi)
    {
        Player.Instance.canMove = false;
        Debug.Log($"[DoAction] Eksekusi aksi: '{aksi}' | bahan: '{bahanSaatIni}'");

        // ─── AMBIL DI LEMARI ───────────────────────────────────────────────────
        if (aksi == "ambil di lemari")
        {
            Transform container = bahanSaatIni switch
            {
                "daging" => containerDaging,
                "tomat"  => containerTomat,
                "kol"    => containerKol,
                "keju"   => containerKeju,
                "roti"   => containerRoti,
                _        => containerDaging
            };

            Debug.Log("[DoAction] Container target: " + container?.name);

            if (container == null)
            {
                Debug.LogError($"[DoAction] Container untuk bahan '{bahanSaatIni}' tidak ditemukan!");
                PseudoCodeCheckerLevel3.Instance.LockForNextInput();
                yield break;
            }

            yield return MoveAndInteract(container);

            // Roti tidak diproses lebih lanjut, langsung simpan di counter.
            // Bahan lain (daging/keju/kol/tomat) langsung dibawa ke aksi berikutnya
            // sehingga tidak perlu jalan balik ke counter untuk mengambilnya lagi.
            if (bahanSaatIni == "roti")
                yield return MoveAndInteract(GetEmptyClearCounter());
        }

        // ─── PANGGANG DAGING ───────────────────────────────────────────────────
        else if (aksi == "panggang daging")
        {
            // Ambil bahan dari counter jika player belum pegang
            if (!Player.Instance.HasKitchenObject())
            {
                Transform bahanDiCounter = GetCounterWithBahan();
                if (bahanDiCounter == null)
                {
                    Debug.LogWarning("[DoAction] Bahan daging tidak ditemukan di counter!");
                    PseudoCodeCheckerLevel3.Instance.LockForNextInput();
                    yield break;
                }

                if (Vector3.Distance(transform.position, bahanDiCounter.position) <= 0.1f)
                {
                    // Sudah dekat — langsung ambil tanpa jeda
                    Vector3 dir = (bahanDiCounter.position - transform.position).normalized;
                    dir.y = 0;
                    if (dir != Vector3.zero) transform.forward = dir;
                    BaseCounter bc = bahanDiCounter.GetComponent<BaseCounter>();
                    if (bc != null) Player.Instance.ForceInteract(bc);
                }
                else
                {
                    yield return MoveAndInteract(bahanDiCounter);
                }
            }

            yield return MoveAndInteract(stoveCounter);

            float _stoveTimeout = 60f;
            float _stoveElapsed = 0f;
            while (!IsStoveFried() && _stoveElapsed < _stoveTimeout)
            {
                _stoveElapsed += Time.deltaTime;
                yield return null;
            }
            if (_stoveElapsed >= _stoveTimeout)
                Debug.LogWarning("[DoAction] Timeout tunggu stove — lanjut anyway");

            yield return MoveAndInteract(stoveCounter);
            yield return MoveAndInteract(GetEmptyClearCounter());
        }

        // ─── POTONG TOMAT / KOL / KEJU ────────────────────────────────────────
        else if (aksi == "potong kol" || aksi == "potong tomat" || aksi == "potong keju")
        {
            // Ambil bahan dari counter jika player belum pegang
            if (!Player.Instance.HasKitchenObject())
            {
                Transform bahanDiCounter = GetCounterWithBahan();
                if (bahanDiCounter == null)
                {
                    Debug.LogWarning($"[DoAction] Bahan '{bahanSaatIni}' tidak ditemukan di counter untuk dipotong!");
                    PseudoCodeCheckerLevel3.Instance.LockForNextInput();
                    yield break;
                }
                yield return MoveAndInteract(bahanDiCounter);
            }

            // Taruh bahan di cutting counter & potong
            yield return MoveAndInteract(cuttingCounter);
            yield return new WaitForSeconds(0.1f);
            yield return DoCutting();

            // Ambil hasil potongan dari cutting counter
            yield return MoveAndInteract(cuttingCounter);
            // Simpan hasil potongan di counter agar player punya tangan kosong
            yield return MoveAndInteract(GetEmptyClearCounter());
        }

        // ─── AMBIL PIRING ──────────────────────────────────────────────────────
        else if (aksi == "ambil piring")
        {
            yield return MoveAndInteract(platesCounter);
        }

        // ─── SIMPAN BAHAN DI PIRING ────────────────────────────────────────────
        else if (aksi == "simpan bahan di piring")
        {
            if (!Player.Instance.HasKitchenObject())
            {
                Debug.LogWarning("[DoAction] Player tidak pegang piring!");
                PseudoCodeCheckerLevel3.Instance.LockForNextInput();
                yield break;
            }

            bool holdingPlate = Player.Instance.GetKitchenObject()
                .GetKitchenObjectSO().name.ToLower().Contains("plate");

            if (holdingPlate)
            {
                // Loop semua clear counter, masukkan setiap bahan ke piring
                bool found = true;
                while (found)
                {
                    found = false;
                    foreach (ClearCounter counter in clearCounters)
                    {
                        if (counter.HasKitchenObject())
                        {
                            string soName = counter.GetKitchenObject()
                                .GetKitchenObjectSO().name.ToLower();
                            if (!soName.Contains("plate"))
                            {
                                yield return MoveAndInteract(counter.transform);
                                found = true;
                                break;
                            }
                        }
                    }
                }
            }
            else
            {
                // Player pegang bahan — cari piring di counter
                Transform plateCounter = null;
                foreach (ClearCounter counter in clearCounters)
                {
                    if (counter.HasKitchenObject())
                    {
                        string soName = counter.GetKitchenObject()
                            .GetKitchenObjectSO().name.ToLower();
                        if (soName.Contains("plate"))
                        {
                            plateCounter = counter.transform;
                            break;
                        }
                    }
                }
                if (plateCounter == null)
                {
                    Debug.LogWarning("[DoAction] Tidak ada piring di counter!");
                    PseudoCodeCheckerLevel3.Instance.LockForNextInput();
                    yield break;
                }
                yield return MoveAndInteract(plateCounter);
            }
        }

        // ─── SIMPAN BAHAN DI COUNTER ──────────────────────────────────────────
        else if (aksi == "simpan bahan di counter")
        {
            if (!Player.Instance.HasKitchenObject())
            {
                Debug.LogWarning("[DoAction] Player tidak pegang bahan untuk disimpan ke counter!");
                PseudoCodeCheckerLevel3.Instance.LockForNextInput();
                yield break;
            }

            Transform emptyCounter = GetEmptyClearCounter();
            yield return MoveAndInteract(emptyCounter);
        }

        // ─── ANTAR KE PELANGGAN ────────────────────────────────────────────────
        else if (aksi == "antar ke pelanggan")
        {
            yield return MoveAndInteract(deliveryCounter);
        }

        else
        {
            Debug.LogWarning($"[DoAction] Aksi tidak dikenal: '{aksi}'");
        }

        PseudoCodeCheckerLevel3.Instance.LockForNextInput();
    }

    // ─────────────────────────────────────────────
    //  CUTTING COROUTINE (reusable)
    // ─────────────────────────────────────────────

    /// <summary>
    /// Lakukan pemotongan sampai IsCuttingDone() true atau maksimal maxAttempts kali.
    /// Pastikan player sudah berada di dekat cuttingCounter sebelum memanggil ini.
    /// </summary>
    private IEnumerator DoCutting(int maxAttempts = 15)
    {
        BaseCounter cutting = cuttingCounter.GetComponent<BaseCounter>();

        if (cutting == null)
        {
            Debug.LogError("[DoCutting] CuttingCounter tidak punya komponen BaseCounter!");
            yield break;
        }

        int attempts = 0;
        while (!IsCuttingDone() && attempts < maxAttempts)
        {
            Debug.Log($"[DoCutting] Attempt {attempts + 1}/{maxAttempts} - ForceInteractAlternate");
            Player.Instance.ForceInteractAlternate(cutting);
            yield return new WaitForSeconds(0.4f);
            attempts++;
        }

        if (IsCuttingDone())
            Debug.Log("[DoCutting] Pemotongan selesai!");
        else
            Debug.LogWarning($"[DoCutting] Gagal memotong setelah {maxAttempts} percobaan. Cek nama SO sliced/chopped/cut.");
    }

    // ─────────────────────────────────────────────
    //  MOVE & INTERACT
    // ─────────────────────────────────────────────

    private IEnumerator MoveAndInteract(Transform target)
    {
        if (target == null)
        {
            Debug.LogWarning("[MoveAndInteract] Target null!");
            yield break;
        }

        Debug.Log("[MoveAndInteract] Jalan ke: " + target.name);
        AutoPlayer.Instance.MoveTo(target.position);
        yield return null; // beri satu frame agar NavMeshAgent mulai hitung path

        float _timeout = 8f;
        float _elapsed = 0f;
        while (AutoPlayer.Instance.isMoving && _elapsed < _timeout)
        {
            _elapsed += Time.deltaTime;
            yield return null;
        }
        if (_elapsed >= _timeout)
            Debug.LogWarning("[MoveAndInteract] Timeout mencapai: " + target.name + " — lanjut anyway");

        AutoPlayer.Instance.Stop();

        Vector3 dirToTarget = (target.position - transform.position).normalized;
        dirToTarget.y = 0;
        if (dirToTarget != Vector3.zero)
            transform.forward = dirToTarget;

        yield return new WaitForSeconds(0.1f);

        BaseCounter counter = target.GetComponent<BaseCounter>();
        if (counter != null)
            Player.Instance.ForceInteract(counter);
        else
            GameInput.Instance.SimulateInteract();

        yield return new WaitForSeconds(0.1f);
    }
}
