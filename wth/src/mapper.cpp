/*
 * mapper.cpp – Manual PE mapper implementation.
 *
 * Handles section copying, base-relocation fixups, and IAT resolution
 * so that a raw PE payload (DLL) can be executed without LoadLibrary.
 */

#include "mapper.h"
#include "ntdefs.h"

#include <cstring>

/* ================================================================== */
/*  Internal helpers                                                   */
/* ================================================================== */

namespace {

/* ---- Validate DOS + NT headers ----------------------------------- */
bool ValidateHeaders(const uint8_t *raw, size_t raw_size,
                     PIMAGE_NT_HEADERS64 *ppNt)
{
    if (raw_size < sizeof(IMAGE_DOS_HEADER))
        return false;

    auto pDos = reinterpret_cast<const IMAGE_DOS_HEADER *>(raw);
    if (pDos->e_magic != IMAGE_DOS_SIGNATURE)
        return false;

    if (static_cast<size_t>(pDos->e_lfanew) + sizeof(IMAGE_NT_HEADERS64) > raw_size)
        return false;

    auto pNt = reinterpret_cast<PIMAGE_NT_HEADERS64>(
        const_cast<uint8_t *>(raw) + pDos->e_lfanew);

    if (pNt->Signature != IMAGE_NT_SIGNATURE)
        return false;

    if (pNt->FileHeader.Machine != IMAGE_FILE_MACHINE_AMD64)
        return false;

    *ppNt = pNt;
    return true;
}

/* ---- Copy PE sections into the allocated image ------------------- */
bool CopySections(uint8_t *base,
                  const uint8_t *raw,
                  PIMAGE_NT_HEADERS64 pNt)
{
    /* Copy headers first (up to SizeOfHeaders).                      */
    memcpy(base, raw, pNt->OptionalHeader.SizeOfHeaders);

    PIMAGE_SECTION_HEADER sec = IMAGE_FIRST_SECTION(pNt);
    for (WORD i = 0; i < pNt->FileHeader.NumberOfSections; ++i) {
        if (sec[i].SizeOfRawData == 0)
            continue;

        memcpy(base + sec[i].VirtualAddress,
               raw  + sec[i].PointerToRawData,
               sec[i].SizeOfRawData);
    }
    return true;
}

/* ---- Apply base relocations -------------------------------------- */
bool ProcessRelocations(uint8_t *base, PIMAGE_NT_HEADERS64 pNt)
{
    const ULONGLONG preferred = pNt->OptionalHeader.ImageBase;
    const LONGLONG  delta     = reinterpret_cast<ULONGLONG>(base) - preferred;

    if (delta == 0)
        return true;   /* Loaded at preferred base – nothing to do.   */

    auto &dir = pNt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_BASERELOC];
    if (dir.VirtualAddress == 0 || dir.Size == 0)
        return (delta == 0);  /* No relocs and delta != 0 → failure.  */

    auto reloc = reinterpret_cast<PIMAGE_BASE_RELOCATION>(base + dir.VirtualAddress);
    const auto relocEnd = reinterpret_cast<uintptr_t>(reloc) + dir.Size;

    while (reinterpret_cast<uintptr_t>(reloc) < relocEnd &&
           reloc->SizeOfBlock >= sizeof(IMAGE_BASE_RELOCATION))
    {
        const DWORD blockRva   = reloc->VirtualAddress;
        const DWORD entryCount =
            (reloc->SizeOfBlock - sizeof(IMAGE_BASE_RELOCATION)) / sizeof(WORD);

        auto entries = reinterpret_cast<const WORD *>(
            reinterpret_cast<const uint8_t *>(reloc) +
            sizeof(IMAGE_BASE_RELOCATION));

        for (DWORD j = 0; j < entryCount; ++j) {
            const WORD type   = entries[j] >> 12;
            const WORD offset = entries[j] & 0x0FFF;

            uint8_t *patchAddr = base + blockRva + offset;

            switch (type) {
            case IMAGE_REL_BASED_ABSOLUTE:
                /* Padding – skip. */
                break;

            case IMAGE_REL_BASED_HIGH:
                *reinterpret_cast<WORD *>(patchAddr) +=
                    static_cast<WORD>(HIWORD(delta));
                break;

            case IMAGE_REL_BASED_LOW:
                *reinterpret_cast<WORD *>(patchAddr) +=
                    static_cast<WORD>(LOWORD(delta));
                break;

            case IMAGE_REL_BASED_HIGHLOW:
                *reinterpret_cast<DWORD *>(patchAddr) +=
                    static_cast<DWORD>(delta);
                break;

            case IMAGE_REL_BASED_DIR64:
                *reinterpret_cast<ULONGLONG *>(patchAddr) +=
                    static_cast<ULONGLONG>(delta);
                break;

            default:
                /* Unknown relocation type – skip defensively.        */
                break;
            }
        }

        reloc = reinterpret_cast<PIMAGE_BASE_RELOCATION>(
            reinterpret_cast<uint8_t *>(reloc) + reloc->SizeOfBlock);
    }

    return true;
}

/* ---- Resolve the Import Address Table ---------------------------- */
bool ResolveImports(uint8_t *base, PIMAGE_NT_HEADERS64 pNt)
{
    auto &dir = pNt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_IMPORT];
    if (dir.VirtualAddress == 0 || dir.Size == 0)
        return true;   /* No imports – perfectly valid.               */

    auto desc = reinterpret_cast<PIMAGE_IMPORT_DESCRIPTOR>(
        base + dir.VirtualAddress);

    for (; desc->Name != 0; ++desc) {
        const char *dllName = reinterpret_cast<const char *>(base + desc->Name);

        HMODULE hMod = LoadLibraryA(dllName);
        if (!hMod)
            return false;

        /* OriginalFirstThunk → Import Name Table (INT / hint-name).
         * FirstThunk         → Import Address Table (IAT).           */
        auto pThunkINT = reinterpret_cast<PIMAGE_THUNK_DATA64>(
            base + (desc->OriginalFirstThunk
                        ? desc->OriginalFirstThunk
                        : desc->FirstThunk));

        auto pThunkIAT = reinterpret_cast<PIMAGE_THUNK_DATA64>(
            base + desc->FirstThunk);

        for (; pThunkINT->u1.AddressOfData != 0; ++pThunkINT, ++pThunkIAT) {

            FARPROC func = nullptr;

            if (IMAGE_SNAP_BY_ORDINAL64(pThunkINT->u1.Ordinal)) {
                /* Import by ordinal. */
                func = GetProcAddress(
                    hMod,
                    MAKEINTRESOURCEA(IMAGE_ORDINAL64(pThunkINT->u1.Ordinal)));
            } else {
                /* Import by name. */
                auto pName = reinterpret_cast<PIMAGE_IMPORT_BY_NAME>(
                    base + pThunkINT->u1.AddressOfData);
                func = GetProcAddress(hMod, pName->Name);
            }

            if (!func)
                return false;

            pThunkIAT->u1.Function = reinterpret_cast<ULONGLONG>(func);
        }
    }

    return true;
}

/* ---- Apply per-section memory protections ------------------------ */
bool ProtectSections(uint8_t *base, PIMAGE_NT_HEADERS64 pNt)
{
    PIMAGE_SECTION_HEADER sec = IMAGE_FIRST_SECTION(pNt);
    for (WORD i = 0; i < pNt->FileHeader.NumberOfSections; ++i) {
        DWORD protect = PAGE_NOACCESS;
        DWORD chr     = sec[i].Characteristics;

        bool r = (chr & IMAGE_SCN_MEM_READ)    != 0;
        bool w = (chr & IMAGE_SCN_MEM_WRITE)   != 0;
        bool x = (chr & IMAGE_SCN_MEM_EXECUTE) != 0;

        if (x && w && r) protect = PAGE_EXECUTE_READWRITE;
        else if (x && r) protect = PAGE_EXECUTE_READ;
        else if (x)      protect = PAGE_EXECUTE;
        else if (w && r) protect = PAGE_READWRITE;
        else if (r)      protect = PAGE_READONLY;

        if (sec[i].SizeOfRawData == 0 && sec[i].Misc.VirtualSize == 0)
            continue;

        SIZE_T regionSize = sec[i].Misc.VirtualSize
                                ? sec[i].Misc.VirtualSize
                                : sec[i].SizeOfRawData;

        DWORD oldProt = 0;
        PVOID sectionBase = base + sec[i].VirtualAddress;

        /* Use ntdll directly to avoid CRT overhead.                  */
        auto pNtProtect = reinterpret_cast<pfnNtProtectVirtualMemory>(
            NtFunc("NtProtectVirtualMemory"));
        if (pNtProtect) {
            pNtProtect(GetCurrentProcess(), &sectionBase,
                       &regionSize, protect, &oldProt);
        } else {
            VirtualProtect(sectionBase, regionSize, protect, &oldProt);
        }
    }
    return true;
}

/* ---- Execute TLS callbacks (if any) ------------------------------ */
void RunTlsCallbacks(uint8_t *base, PIMAGE_NT_HEADERS64 pNt, DWORD reason)
{
    auto &dir = pNt->OptionalHeader.DataDirectory[IMAGE_DIRECTORY_ENTRY_TLS];
    if (dir.VirtualAddress == 0 || dir.Size == 0)
        return;

    auto tls = reinterpret_cast<PIMAGE_TLS_DIRECTORY64>(
        base + dir.VirtualAddress);

    auto callbacks = reinterpret_cast<PIMAGE_TLS_CALLBACK *>(
        tls->AddressOfCallBacks);
    if (!callbacks)
        return;

    for (; *callbacks; ++callbacks) {
        (*callbacks)(base, reason, nullptr);
    }
}

} /* anonymous namespace */

/* ================================================================== */
/*  Public API                                                         */
/* ================================================================== */

namespace mapper {

bool MapRawPe(const uint8_t *raw_pe, size_t raw_size, MappedImage &out)
{
    /* 0. Zero the output. */
    memset(&out, 0, sizeof(out));

    /* 1. Validate headers. */
    PIMAGE_NT_HEADERS64 pNt = nullptr;
    if (!ValidateHeaders(raw_pe, raw_size, &pNt))
        return false;

    const SIZE_T imageSize = pNt->OptionalHeader.SizeOfImage;

    /* 2. Allocate memory – try preferred base first, fall back. */
    auto pNtAlloc = reinterpret_cast<pfnNtAllocateVirtualMemory>(
        NtFunc("NtAllocateVirtualMemory"));

    LPVOID base = nullptr;
    SIZE_T allocSize = imageSize;

    if (pNtAlloc) {
        /* Try preferred base. */
        base = reinterpret_cast<LPVOID>(pNt->OptionalHeader.ImageBase);
        NTSTATUS st = pNtAlloc(
            GetCurrentProcess(), &base, 0, &allocSize,
            MEM_RESERVE | MEM_COMMIT, PAGE_EXECUTE_READWRITE);

        if (!NT_SUCCESS(st)) {
            base      = nullptr;
            allocSize = imageSize;
            st = pNtAlloc(
                GetCurrentProcess(), &base, 0, &allocSize,
                MEM_RESERVE | MEM_COMMIT, PAGE_EXECUTE_READWRITE);
            if (!NT_SUCCESS(st))
                return false;
        }
    } else {
        base = VirtualAlloc(
            reinterpret_cast<LPVOID>(pNt->OptionalHeader.ImageBase),
            imageSize, MEM_RESERVE | MEM_COMMIT, PAGE_EXECUTE_READWRITE);

        if (!base) {
            base = VirtualAlloc(
                nullptr, imageSize,
                MEM_RESERVE | MEM_COMMIT, PAGE_EXECUTE_READWRITE);
            if (!base)
                return false;
        }
    }

    /* 3. Copy sections. */
    if (!CopySections(static_cast<uint8_t *>(base), raw_pe, pNt))
        goto fail;

    /* Re-locate pNt to point inside the newly-copied headers.        */
    {
        auto pDos = reinterpret_cast<PIMAGE_DOS_HEADER>(base);
        pNt = reinterpret_cast<PIMAGE_NT_HEADERS64>(
            static_cast<uint8_t *>(base) + pDos->e_lfanew);
    }

    /* 4. Base relocations. */
    if (!ProcessRelocations(static_cast<uint8_t *>(base), pNt))
        goto fail;

    /* 5. Resolve IAT. */
    if (!ResolveImports(static_cast<uint8_t *>(base), pNt))
        goto fail;

    /* 6. Apply section protections. */
    ProtectSections(static_cast<uint8_t *>(base), pNt);

    /* 7. Run TLS callbacks before entry point. */
    RunTlsCallbacks(static_cast<uint8_t *>(base), pNt, DLL_PROCESS_ATTACH);

    /* 8. Fill output. */
    out.base        = base;
    out.size        = imageSize;
    out.entry_point = (pNt->OptionalHeader.AddressOfEntryPoint != 0)
        ? static_cast<uint8_t *>(base) + pNt->OptionalHeader.AddressOfEntryPoint
        : nullptr;

    return true;

fail:
    if (base) {
        SIZE_T freeSize = 0;
        auto pNtFree = reinterpret_cast<pfnNtFreeVirtualMemory>(
            NtFunc("NtFreeVirtualMemory"));
        if (pNtFree) {
            pNtFree(GetCurrentProcess(), &base, &freeSize, MEM_RELEASE);
        } else {
            VirtualFree(base, 0, MEM_RELEASE);
        }
    }
    return false;
}

BOOL CallEntryPoint(const MappedImage &img, DWORD reason)
{
    if (!img.entry_point)
        return FALSE;

    using DllMain_t = BOOL(WINAPI *)(HINSTANCE, DWORD, LPVOID);
    auto pEntry = reinterpret_cast<DllMain_t>(img.entry_point);
    return pEntry(static_cast<HINSTANCE>(img.base), reason, nullptr);
}

} /* namespace mapper */
