.PHONY: build test

ifeq ($(OS),Windows_NT)
SHELL := powershell.exe
.SHELLFLAGS := -NoProfile -ExecutionPolicy Bypass -Command
else
$(error WinMemoryCleaner targets .NET Framework 4.0 (WPF) and requires Windows with MSBuild.)
endif

build:
	& '.\.github\scripts\invoke-build-and-test.ps1' -SkipRestore -SkipTests

test:
	& '.\.github\scripts\invoke-build-and-test.ps1' -SkipRestore
