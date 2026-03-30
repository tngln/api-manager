# API Manager

A small Windows Forms app for storing API keys locally.

## Build

```bat
build.bat
```

Output:

`APIMgr\bin\Release\net48\APIMgr.exe`

## Data

Data is stored at:

`%AppData%\APIMgr\data.db`

The file content is Base64-encoded, and API keys are additionally protected with DPAPI for the current user.
