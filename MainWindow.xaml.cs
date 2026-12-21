name: Build ROBRUNRedux

on:
  push:
    branches: [ main, master ]
  workflow_dispatch:

jobs:
  build:
    runs-on: windows-latest

    steps:
      - name: Checkout repository
        uses: actions/checkout@v4

      - name: Setup .NET 8
        uses: actions/setup-dotnet@v4
        with:
          dotnet-version: '8.0.x'

      - name: Restore dependencies
        run: dotnet restore ROBRUNRedux.csproj

      - name: Build (Release)
        run: dotnet build ROBRUNRedux.csproj -c Release --no-restore

      - name: Publish single-file self-contained executable
        run: >
          dotnet publish ROBRUNRedux.csproj
          -c Release
          -r win-x64
          --self-contained true
          -p:PublishSingleFile=true
          -p:IncludeNativeLibrariesForSelfExtract=true
          -p:EnableCompressionInSingleFile=true
          -o publish

      - name: Upload artifact
        uses: actions/upload-artifact@v4
        with:
          name: ROBRUNRedux-Windows-x64
          path: publish/ROBRUNRedux.exe
          if-no-files-found: error
