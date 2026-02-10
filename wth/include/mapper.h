#pragma once
/*
 * mapper.h – Manual PE mapper interface.
 *
 * Maps a raw PE image (DLL) into the current process, applies base
 * relocations, resolves the Import Address Table, and returns a pointer
 * to the mapped image together with its entry-point address.
 */

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#include <windows.h>
#include <cstdint>

namespace mapper {

/* Opaque handle returned after a successful map.                     */
struct MappedImage {
    LPVOID  base;            /* Allocated base of the mapped image    */
    SIZE_T  size;            /* SizeOfImage                           */
    LPVOID  entry_point;     /* VA of the AddressOfEntryPoint         */
};

/*
 * MapRawPe – Map a raw PE file buffer into the current process.
 *
 * @param raw_pe      Pointer to the raw PE bytes (MZ header at offset 0).
 * @param raw_size    Size of the raw PE buffer in bytes.
 * @param out         Receives mapping information on success.
 *
 * @return true on success, false on any error.
 *
 * Internally this function:
 *   1. Validates the DOS / NT headers.
 *   2. Allocates RWX memory of SizeOfImage bytes.
 *   3. Copies each PE section into the allocation.
 *   4. Applies base relocations (IMAGE_DIRECTORY_ENTRY_BASERELOC).
 *   5. Resolves the IAT        (IMAGE_DIRECTORY_ENTRY_IMPORT).
 *   6. Fills out `out` and returns.
 */
bool MapRawPe(const uint8_t *raw_pe, size_t raw_size, MappedImage &out);

/*
 * CallEntryPoint – Invoke the DllMain of a mapped image.
 *
 * @param img         A previously-mapped image.
 * @param reason      fdwReason value (DLL_PROCESS_ATTACH, …).
 *
 * @return The BOOL returned by DllMain.
 */
BOOL CallEntryPoint(const MappedImage &img, DWORD reason);

} /* namespace mapper */
