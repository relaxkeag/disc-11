# CMakeLists.txt – Waiting Thread Hijacking (profapi.dll proxy)
#
# Build:
#   cmake -B build -G "Visual Studio 17 2022" -A x64
#   cmake --build build --config Release
#
# Output:
#   build/Release/profapi.dll
#
# Deployment:
#   1. Copy profapi.dll next to the target executable (AnyDesk or RustDesk).
#   2. Rename the real C:\Windows\System32\profapi.dll copy placed alongside
#      as "profapi_orig.dll" so that forwarded exports resolve correctly.
#   3. Place the raw PE payload as "payload.bin" in the same directory,
#      *or* embed it as RT_RCDATA resource with ID 101 at compile time.

cmake_minimum_required(VERSION 3.15)
project(wth_profapi LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 17)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

# ---- Source files ------------------------------------------------- #

set(SOURCES
    src/dllmain.cpp
    src/mapper.cpp
    src/wth.cpp
    src/scrubber.cpp
)

set(HEADERS
    include/ntdefs.h
    include/mapper.h
    include/wth.h
    include/scrubber.h
)

# ---- DLL target -------------------------------------------------- #

add_library(profapi SHARED ${SOURCES} ${HEADERS} exports.def)

target_include_directories(profapi PRIVATE ${CMAKE_CURRENT_SOURCE_DIR}/include)

# The output binary must be named exactly "profapi.dll".
set_target_properties(profapi PROPERTIES
    OUTPUT_NAME "profapi"
    PREFIX      ""
    SUFFIX      ".dll"
)

# ---- Compiler / linker flags ------------------------------------- #

if(MSVC)
    target_compile_options(profapi PRIVATE
        /W4             # High warning level
        /GS-            # No buffer-security check (smaller, no CRT dep)
        /Oi             # Intrinsics
        /O2             # Optimise for speed
        /GL             # Whole-program optimisation
    )

    target_link_options(profapi PRIVATE
        /LTCG           # Link-time code generation
        /OPT:REF        # Remove unreferenced code
        /OPT:ICF        # Fold identical COMDATs
        /NODEFAULTLIB:msvcrt.lib   # Avoid CRT conflicts in Release
    )
else()
    # MinGW / Clang on Windows
    target_compile_options(profapi PRIVATE
        -Wall -Wextra -O2
    )
endif()
