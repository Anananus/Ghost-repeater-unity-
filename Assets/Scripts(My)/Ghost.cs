using System.Collections.Generic;
using UnityEngine;
using TMPro;

public class Ghost : MonoBehaviour
{
    
    public GameObject player;    // Игрок, за которым мы следим
    public Transform spawn;      // Место, куда игрок возвращается после круга

    public GameObject ghostPrefab;  // Префаб призрака, который будет повторять лучший круг
    private GameObject ghostInstance; // Экземпляр призрака в сцене

    public TMP_Text currentTimeText; // Текст для текущего времени круга
    public TMP_Text bestTimeText;    // Текст для лучшего времени

    // Структура кадра пути: хранит позицию и поворот игрока в конкретный момент
    [System.Serializable]
    public struct GhostFrame
    {
        public Vector3 position;
        public Quaternion rotation;

        public GhostFrame(Vector3 pos, Quaternion rot)
        {
            position = pos;
            rotation = rot;
        }
    }

    // Списки для записи пути текущего круга и лучшего круга
    private List<GhostFrame> ghostWay = new List<GhostFrame>();
    private List<GhostFrame> ghostWayBest = new List<GhostFrame>();

    private int ghostPlaybackIndex = 0; // Индекс кадра для воспроизведения призрака
    private bool isLapActive = false;   // Флаг: сейчас игрок в активном круге или нет
    private Vector3 lastPlayerPosition; // Последняя позиция игрока для отслеживания движения

    void Start()
    {
        // Запоминаем стартовую позицию игрока
        lastPlayerPosition = player.transform.position;

        // Если есть лучший путь, создаём призрака в начале трассы
        if (ghostPrefab != null && ghostWayBest.Count > 0)
        {
            ghostInstance = Instantiate(ghostPrefab, ghostWayBest[0].position, ghostWayBest[0].rotation);
        }
    }
    // Решил реализовать запись и повтор движений для призрака в FixedUpdate, для большей точности 
    void FixedUpdate()
    {
        // Если игрок двинулся с точки спавна, начинаем новый круг
        if (!isLapActive && Vector3.Distance(player.transform.position, spawn.position) > 0.1f)
        {
            StartLap();
        }

        // Если круг не активен, ничего не делаем
        if (!isLapActive) return;

        // Записываем текущую позицию и поворот игрока в путь текущего круга
        ghostWay.Add(new GhostFrame(player.transform.position, player.transform.rotation));

        // Обновляем UI с текущим временем круга
        float currentTime = ghostWay.Count * Time.fixedDeltaTime;
        currentTimeText.text = $"Время: {currentTime:0.000} сек";

        // Если призрак существует и есть лучший круг — двигаем его по сохранённым кадрам
        if (ghostInstance != null && ghostWayBest.Count > 0)
        {
            if (ghostPlaybackIndex < ghostWayBest.Count)
            {
                ghostInstance.transform.position = ghostWayBest[ghostPlaybackIndex].position;
                ghostInstance.transform.rotation = ghostWayBest[ghostPlaybackIndex].rotation;
                ghostPlaybackIndex++;
            }
        }

        // Обновляем последнюю позицию игрока (можно использовать для других проверок движения)
        lastPlayerPosition = player.transform.position;
    }

    void OnTriggerEnter(Collider other)
    {
        if (!isLapActive) return; // Игнорируем столкновения, если круг не активен

        if (other.CompareTag("Player"))
        {
            // Останавливаем игрока и телепортируем его на точку спавна
            Rigidbody rb = other.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.MovePosition(spawn.position);
                rb.MoveRotation(spawn.rotation);
            }

            float currentTime = ghostWay.Count * Time.fixedDeltaTime;

            // Проверяем, является ли этот круг лучшим
            if (ghostWayBest.Count == 0 || ghostWay.Count < ghostWayBest.Count)
            {
                ghostWayBest = new List<GhostFrame>(ghostWay); // сохраняем новый рекорд
                bestTimeText.text = $"Лучшее: {currentTime:0.000} сек";

                // Если призрак ещё не создан — создаём его
                if (ghostInstance == null && ghostPrefab != null)
                {
                    ghostInstance = Instantiate(ghostPrefab, ghostWayBest[0].position, ghostWayBest[0].rotation);
                }
            }

            // Сбрасываем путь текущего круга и индекс воспроизведения призрака
            ghostWay.Clear();
            ghostPlaybackIndex = 0;

            // Отмечаем круг как завершённый
            isLapActive = false;
        }
    }

    private void StartLap()
    {
        // Начинаем новый круг
        ghostWay.Clear();
        ghostPlaybackIndex = 0;
        isLapActive = true;

        // Ставим призрака на начало лучшего пути, если он есть
        if (ghostInstance != null && ghostWayBest.Count > 0)
        {
            ghostInstance.transform.position = ghostWayBest[0].position;
            ghostInstance.transform.rotation = ghostWayBest[0].rotation;
        }
    }
}
