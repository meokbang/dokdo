using System;
using System.Collections.Generic;

// 건물에서 나올 때 사용할 복귀 정보입니다.
[Serializable]
public class MapReturnData
{
    public string scenePath;
    public Vector3SaveData position;
}

// JSON으로 저장할 좌표입니다.
[Serializable]
public class Vector3SaveData
{
    public float x;
    public float y;
    public float z;
}

// 저장 파일에 들어갈 전체 데이터입니다.
[Serializable]
public class GameSaveData
{
    // 나중에 저장 형식이 바뀔 때 구분하기 위한 버전입니다.
    public int version = 1;

    // 저장 시점의 현재 맵과 플레이어 위치입니다.
    public string currentScenePath;
    public Vector3SaveData playerPosition;

    // 이미 획득한 아이템 목록입니다.
    public List<ItemAcquisitionRecord> itemRecords =
        new List<ItemAcquisitionRecord>();

    // 건물 내부에서 저장했을 때 필요한 외부 복귀 정보입니다.
    public List<MapReturnData> returnLocations =
        new List<MapReturnData>();
}