using System;
using System.IO;
using System.Text;
using UnityEngine;

// 슬롯별 저장 파일을 관리합니다.
// GameObject에 붙이지 않고 SaveFileManager.Save(...)처럼 사용합니다.
public static class SaveFileManager
{
    public const int SlotCount = 3;

    // 저장 위치는 실행 환경에 따라 Unity가 정합니다.
    // Assets 폴더 밖에 저장되므로 게임을 종료해도 파일이 남습니다.
    private static string SaveDirectory =>
        Path.Combine(Application.persistentDataPath, "Saves");

    // 슬롯 번호는 1, 2, 3만 허용합니다.
    private static bool IsValidSlot(int slot)
    {
        return slot >= 1 && slot <= SlotCount;
    }

    private static string GetFilePath(int slot)
    {
        return Path.Combine(SaveDirectory, $"save{slot}.json");
    }

    // 파일에 담을 수 있는 정상적인 데이터인지 확인합니다.
    private static bool IsValidData(SaveData data)
    {
        if (data == null ||
            data.version != 1 ||
            string.IsNullOrWhiteSpace(data.scenePath))
        {
            return false;
        }

        Vector3 position = data.playerPosition;

        return IsFinite(position.x) &&
               IsFinite(position.y) &&
               IsFinite(position.z) &&
               !double.IsNaN(data.playTimeSeconds) &&
               !double.IsInfinity(data.playTimeSeconds) &&
               data.playTimeSeconds >= 0;
    }

    private static bool IsFinite(float value)
    {
        return !float.IsNaN(value) && !float.IsInfinity(value);
    }

    // 해당 슬롯에 파일이 존재하는지 확인합니다.
    // 파일이 정상적으로 읽히는지는 Load로 별도 확인해야 합니다.
    public static bool HasSave(int slot)
    {
        return IsValidSlot(slot) && File.Exists(GetFilePath(slot));
    }

    // 데이터를 저장합니다. 성공하면 true, 실패하면 false를 반환합니다.
    // 기존 파일이 있으면 덮어쓰므로 확인창 처리는 호출 전에 해야 합니다.
    public static bool Save(int slot, SaveData data)
    {
        if (!IsValidSlot(slot) || !IsValidData(data))
        {
            Debug.LogError("저장 실패: 슬롯 번호나 저장 데이터가 올바르지 않습니다.");
            return false;
        }

        string path = GetFilePath(slot);
        string tempPath = path + ".tmp";

        try
        {
            Directory.CreateDirectory(SaveDirectory);

            string json = JsonUtility.ToJson(data, true);

            // 먼저 임시 파일에 기록합니다.
            // 기록 도중 실패했을 때 기존 저장 파일을 보호하기 위한 방식입니다.
            File.WriteAllText(tempPath, json, Encoding.UTF8);

            if (File.Exists(path))
            {
                File.Replace(tempPath, path, null);
            }
            else
            {
                File.Move(tempPath, path);
            }

            GameProgressSnapshot.MarkSaved(data);
            return true;
        }
        catch (Exception exception)
        {
            Debug.LogError($"슬롯 {slot} 저장 실패: {exception.Message}");
            return false;
        }
    }

    // 파일 상태를 구분합니다.
    // 빈 슬롯과 손상된 파일을 UI에서 다르게 처리할 수 있습니다.
    public enum LoadResult
    {
        Success,
        Empty,
        InvalidSlot,
        InvalidData,
        ReadError
    }

    public static LoadResult Load(int slot, out SaveData data)
    {
        data = null;

        if (!IsValidSlot(slot))
            return LoadResult.InvalidSlot;

        string path = GetFilePath(slot);

        if (!File.Exists(path))
            return LoadResult.Empty;

        try
        {
            string json = File.ReadAllText(path, Encoding.UTF8);
            SaveData loadedData = JsonUtility.FromJson<SaveData>(json);

            if (!IsValidData(loadedData))
                return LoadResult.InvalidData;

            data = loadedData;
            return LoadResult.Success;
        }
        catch (ArgumentException exception)
        {
            Debug.LogWarning($"슬롯 {slot} 데이터 오류: {exception.Message}");
            return LoadResult.InvalidData;
        }
        catch (Exception exception)
        {
            Debug.LogError($"슬롯 {slot} 읽기 실패: {exception.Message}");
            return LoadResult.ReadError;
        }
    }

// 지정한 슬롯 파일을 삭제합니다.
// 확인창에서 사용자가 삭제에 동의한 뒤에만 호출하세요.
public static bool Delete(int slot)
{
    if (!IsValidSlot(slot))
    {
        Debug.LogError("삭제 실패: 슬롯 번호가 올바르지 않습니다.");
        return false;
    }

    try
    {
        string path = GetFilePath(slot);

        // 이미 파일이 없다면 삭제가 완료된 상태로 취급합니다.
        if (File.Exists(path))
            File.Delete(path);

        return true;
    }
    catch (Exception exception)
    {
        Debug.LogError(
            $"슬롯 {slot} 삭제 실패: {exception.Message}");

        return false;
    }
}
}
