#pragma once
/*
 * wth.h – Waiting Thread Hijacking interface.
 *
 * Locates a thread in the current process that is blocked in WrQueue
 * wait-reason, builds a small trampoline, and overwrites the thread's
 * stack return address so that when it wakes, it executes our mapped
 * payload's entry point.
 */

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#include <windows.h>
#include <cstdint>

namespace wth {

/* Information about the hijacked thread. Kept around so we can clean
 * up the trampoline allocation after the payload has run.            */
struct HijackContext {
    DWORD   threadId;            /* TID of the hijacked thread        */
    HANDLE  hThread;             /* Handle (THREAD_ALL_ACCESS)        */
    LPVOID  trampolineBase;      /* Allocated trampoline memory       */
    SIZE_T  trampolineSize;      /* Size of the allocation            */
    uint64_t originalRetAddr;    /* Saved original return address     */
};

/*
 * FindAndHijack – Full WTH pipeline.
 *
 * @param entryPoint   VA of the mapped payload entry-point.
 * @param mappedBase   VA of the mapped image base (passed as hinstDLL).
 * @param ctx          Receives hijack context for later cleanup.
 *
 * @return true if the hijack was set up and the thread has been
 *         resumed; false on any error.
 *
 * Steps performed:
 *   1. NtQuerySystemInformation(SystemProcessInformation) to find
 *      threads in our process that are in Waiting / WrQueue state.
 *   2. OpenThread(THREAD_ALL_ACCESS) on the best candidate.
 *   3. SuspendThread, GetThreadContext → read RSP.
 *   4. ReadProcessMemory at [RSP] to capture the original return address.
 *   5. Build a position-independent trampoline that:
 *        a. Calls entryPoint(mappedBase, DLL_PROCESS_ATTACH, 0).
 *        b. Jumps back to the original return address.
 *   6. WriteProcessMemory to overwrite [RSP] with trampoline address.
 *   7. ResumeThread.
 */
bool FindAndHijack(LPVOID entryPoint,
                   LPVOID mappedBase,
                   HijackContext &ctx);

/*
 * Cleanup – Free trampoline memory and close handles.
 *
 * Safe to call even if the hijack was not set up (fields are zeroed).
 */
void Cleanup(HijackContext &ctx);

} /* namespace wth */
