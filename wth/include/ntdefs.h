#pragma once
/*
 * ntdefs.h – Undocumented NT structures and dynamic API resolution helpers
 *            required for Waiting-Thread Hijacking and PEB unlinking.
 *
 * All definitions are taken from publicly-available documentation
 * (phnt, ReactOS, Process Hacker, etc.).
 */

#ifndef WIN32_LEAN_AND_MEAN
#define WIN32_LEAN_AND_MEAN
#endif
#include <windows.h>
#include <winternl.h>   /* PEB, TEB, UNICODE_STRING, etc. */

#ifdef __cplusplus
extern "C" {
#endif

/* ------------------------------------------------------------------ */
/*  SystemProcessInformation (class 5)                                */
/* ------------------------------------------------------------------ */
#ifndef STATUS_INFO_LENGTH_MISMATCH
#define STATUS_INFO_LENGTH_MISMATCH ((NTSTATUS)0xC0000004L)
#endif

#ifndef NT_SUCCESS
#define NT_SUCCESS(Status) (((NTSTATUS)(Status)) >= 0)
#endif

/* Thread wait reasons (KWAIT_REASON) – partial list.                 */
typedef enum _KWAIT_REASON_EX {
    Executive        = 0,
    FreePage         = 1,
    PageIn           = 2,
    PoolAllocation   = 3,
    DelayExecution   = 4,
    Suspended        = 5,
    UserRequest      = 6,
    WrQueue          = 7,   /* <-- the one we target                 */
    WrLpcReceive     = 8,
    WrLpcReply       = 9,
    WrVirtualMemory  = 10,
    WrPageOut        = 11,
    WrRendezvous     = 12,
    WrKeyedEvent     = 13,
    WrTerminated     = 14,
    WrProcessInSwap  = 15,
    WrCpuRateControl = 16,
    WrCalloutStack   = 17,
    WrKernel         = 18,
    WrResource       = 19,
    WrPushLock       = 20,
    WrMutex          = 21,
    WrQuantumEnd     = 22,
    WrDispatchInt    = 23,
    WrPreempted      = 24,
    WrYieldExecution = 25,
    WrFastMutex      = 26,
    WrGuardedMutex   = 27,
    WrRundown        = 28,
    MaximumWaitReason
} KWAIT_REASON_EX;

/* Thread state values (KTHREAD_STATE) – partial list.                */
typedef enum _KTHREAD_STATE_EX {
    Initialized  = 0,
    Ready        = 1,
    Running      = 2,
    Standby      = 3,
    Terminated   = 4,
    Waiting      = 5,
    Transition   = 6,
    DeferredReady = 7,
    GateWaitObsolete = 8,
    WaitingForProcessInSwap = 9,
    MaximumThreadState
} KTHREAD_STATE_EX;

/* Per-thread information inside SYSTEM_PROCESS_INFORMATION.          */
typedef struct _SYSTEM_THREAD_INFORMATION_EX {
    LARGE_INTEGER KernelTime;
    LARGE_INTEGER UserTime;
    LARGE_INTEGER CreateTime;
    ULONG         WaitTime;
    PVOID         StartAddress;
    CLIENT_ID     ClientId;
    LONG          Priority;
    LONG          BasePriority;
    ULONG         ContextSwitches;
    ULONG         ThreadState;      /* KTHREAD_STATE_EX              */
    ULONG         WaitReason;       /* KWAIT_REASON_EX               */
} SYSTEM_THREAD_INFORMATION_EX, *PSYSTEM_THREAD_INFORMATION_EX;

/* Per-process block returned by SystemProcessInformation.            */
typedef struct _SYSTEM_PROCESS_INFORMATION_EX {
    ULONG          NextEntryOffset;
    ULONG          NumberOfThreads;
    LARGE_INTEGER  WorkingSetPrivateSize;
    ULONG          HardFaultCount;
    ULONG          NumberOfThreadsHighWatermark;
    ULONGLONG      CycleTime;
    LARGE_INTEGER  CreateTime;
    LARGE_INTEGER  UserTime;
    LARGE_INTEGER  KernelTime;
    UNICODE_STRING ImageName;
    LONG           BasePriority;
    HANDLE         UniqueProcessId;
    HANDLE         InheritedFromUniqueProcessId;
    ULONG          HandleCount;
    ULONG          SessionId;
    ULONG_PTR      UniqueProcessKey;
    SIZE_T         PeakVirtualSize;
    SIZE_T         VirtualSize;
    ULONG          PageFaultCount;
    SIZE_T         PeakWorkingSetSize;
    SIZE_T         WorkingSetSize;
    SIZE_T         QuotaPeakPagedPoolUsage;
    SIZE_T         QuotaPagedPoolUsage;
    SIZE_T         QuotaPeakNonPagedPoolUsage;
    SIZE_T         QuotaNonPagedPoolUsage;
    SIZE_T         PagefileUsage;
    SIZE_T         PeakPagefileUsage;
    SIZE_T         PrivatePageCount;
    LARGE_INTEGER  ReadOperationCount;
    LARGE_INTEGER  WriteOperationCount;
    LARGE_INTEGER  OtherOperationCount;
    LARGE_INTEGER  ReadTransferCount;
    LARGE_INTEGER  WriteTransferCount;
    LARGE_INTEGER  OtherTransferCount;
    SYSTEM_THREAD_INFORMATION_EX Threads[1]; /* variable length       */
} SYSTEM_PROCESS_INFORMATION_EX, *PSYSTEM_PROCESS_INFORMATION_EX;

/* ------------------------------------------------------------------ */
/*  PEB and LDR structures for module unlinking                       */
/* ------------------------------------------------------------------ */

/* Fully-linked loader data-table entry (superset of winternl.h).     */
typedef struct _LDR_DATA_TABLE_ENTRY_FULL {
    LIST_ENTRY     InLoadOrderLinks;
    LIST_ENTRY     InMemoryOrderLinks;
    LIST_ENTRY     InInitializationOrderLinks;
    PVOID          DllBase;
    PVOID          EntryPoint;
    ULONG          SizeOfImage;
    UNICODE_STRING FullDllName;
    UNICODE_STRING BaseDllName;
    ULONG          Flags;
    USHORT         LoadCount;
    USHORT         TlsIndex;
    union {
        LIST_ENTRY HashLinks;
        struct {
            PVOID  SectionPointer;
            ULONG  CheckSum;
        };
    };
    union {
        ULONG      TimeDateStamp;
        PVOID      LoadedImports;
    };
    PVOID          EntryPointActivationContext;
    PVOID          PatchInformation;
    LIST_ENTRY     ForwarderLinks;
    LIST_ENTRY     ServiceTagLinks;
    LIST_ENTRY     StaticLinks;
} LDR_DATA_TABLE_ENTRY_FULL, *PLDR_DATA_TABLE_ENTRY_FULL;

/* ------------------------------------------------------------------ */
/*  Function-pointer typedefs for dynamic resolution                  */
/* ------------------------------------------------------------------ */

typedef NTSTATUS(NTAPI *pfnNtQuerySystemInformation)(
    ULONG  SystemInformationClass,
    PVOID  SystemInformation,
    ULONG  SystemInformationLength,
    PULONG ReturnLength);

typedef NTSTATUS(NTAPI *pfnNtQueryInformationThread)(
    HANDLE          ThreadHandle,
    ULONG           ThreadInformationClass,
    PVOID           ThreadInformation,
    ULONG           ThreadInformationLength,
    PULONG          ReturnLength);

typedef NTSTATUS(NTAPI *pfnNtReadVirtualMemory)(
    HANDLE  ProcessHandle,
    PVOID   BaseAddress,
    PVOID   Buffer,
    SIZE_T  NumberOfBytesToRead,
    PSIZE_T NumberOfBytesRead);

typedef NTSTATUS(NTAPI *pfnNtWriteVirtualMemory)(
    HANDLE  ProcessHandle,
    PVOID   BaseAddress,
    PVOID   Buffer,
    SIZE_T  NumberOfBytesToWrite,
    PSIZE_T NumberOfBytesWritten);

typedef NTSTATUS(NTAPI *pfnNtProtectVirtualMemory)(
    HANDLE  ProcessHandle,
    PVOID  *BaseAddress,
    PSIZE_T RegionSize,
    ULONG   NewProtect,
    PULONG  OldProtect);

typedef NTSTATUS(NTAPI *pfnNtAllocateVirtualMemory)(
    HANDLE  ProcessHandle,
    PVOID  *BaseAddress,
    ULONG_PTR ZeroBits,
    PSIZE_T RegionSize,
    ULONG   AllocationType,
    ULONG   Protect);

typedef NTSTATUS(NTAPI *pfnNtFreeVirtualMemory)(
    HANDLE  ProcessHandle,
    PVOID  *BaseAddress,
    PSIZE_T RegionSize,
    ULONG   FreeType);

/* ------------------------------------------------------------------ */
/*  Inline helper – resolve an ntdll export by hash-less name         */
/* ------------------------------------------------------------------ */
inline FARPROC NtFunc(const char *name) {
    static HMODULE hNtdll = GetModuleHandleA("ntdll.dll");
    return GetProcAddress(hNtdll, name);
}

#ifdef __cplusplus
} /* extern "C" */
#endif
