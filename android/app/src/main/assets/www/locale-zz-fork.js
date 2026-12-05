// PhoneBox interface texts of this fork's own additions: Action history and the command widget's "run only when tapped",
// second tap and time limit. Uses the deep merge of locale-zz-clipboard.js and loads after it.
window.PhoneBoxLocaleData = Object.assign(pbClipboardMerge(window.PhoneBoxLocaleData || {}, {
  "en": {
    "strings": {
      "s.nav.history": "Action history",
      "s.history.lead": "What the phone made this computer do: commands run by a tap, processes ended, answers to AI agents' prompts and keys pressed. Kept on this computer only; the phone cannot read it.",
      "s.history.clear": "Clear",
      "s.history.clearAsk": "Clear the whole action history?",
      "s.history.empty": "Nothing yet.",
      "s.history.all": "All",
      "s.history.command": "Command",
      "s.history.kill": "Process ended",
      "s.history.approval": "AI prompt",
      "s.history.shortcut": "Shortcut",
      "w.tapToRun": "Tap to run",
      "w.tapAgain": "Tap again to run",
      "w.cmdExpand": "Show the whole output",
      "w.cmdRun": "Run"
    }
  },
  "es": {
    "strings": {
      "s.nav.history": "Historial de acciones",
      "s.history.lead": "Lo que el teléfono le hizo hacer a este ordenador: comandos ejecutados con un toque, procesos terminados, respuestas a los prompts de agentes de IA y teclas pulsadas. Se guarda solo en este ordenador; el teléfono no puede leerlo.",
      "s.history.clear": "Borrar",
      "s.history.clearAsk": "¿Borrar todo el historial de acciones?",
      "s.history.empty": "Todavía no hay nada.",
      "s.history.all": "Todo",
      "s.history.command": "Comando",
      "s.history.kill": "Proceso terminado",
      "s.history.approval": "Prompt de IA",
      "s.history.shortcut": "Atajo",
      "w.tapToRun": "Toca para ejecutar",
      "w.tapAgain": "Toca otra vez para ejecutar",
      "w.cmdExpand": "Ver toda la salida",
      "w.cmdRun": "Ejecutar"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "Ejecutar solo al tocar (nunca por sí solo)",
      "Ask for a second tap before running": "Pedir un segundo toque antes de ejecutar",
      "Stop it after (seconds)": "Detenerlo tras (segundos)"
    }
  },
  "tr": {
    "strings": {
      "s.nav.history": "İşlem geçmişi",
      "s.history.lead": "Telefonun bu bilgisayara yaptırdıkları: dokunarak çalıştırılan komutlar, sonlandırılan işlemler, yapay zekâ ajanlarının istemlerine verilen yanıtlar ve basılan tuşlar. Yalnızca bu bilgisayarda tutulur; telefon okuyamaz.",
      "s.history.clear": "Temizle",
      "s.history.clearAsk": "Tüm işlem geçmişi temizlensin mi?",
      "s.history.empty": "Henüz bir şey yok.",
      "s.history.all": "Tümü",
      "s.history.command": "Komut",
      "s.history.kill": "İşlem sonlandırıldı",
      "s.history.approval": "Yapay zekâ istemi",
      "s.history.shortcut": "Kısayol",
      "w.tapToRun": "Çalıştırmak için dokunun",
      "w.tapAgain": "Çalıştırmak için yeniden dokunun",
      "w.cmdExpand": "Tüm çıktıyı göster",
      "w.cmdRun": "Çalıştır"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "Yalnızca dokununca çalıştır (asla kendiliğinden değil)",
      "Ask for a second tap before running": "Çalıştırmadan önce ikinci bir dokunuş iste",
      "Stop it after (seconds)": "Şu süreden sonra durdur (saniye)"
    }
  },
  "de": {
    "strings": {
      "s.nav.history": "Aktionsverlauf",
      "s.history.lead": "Was das Telefon diesen Computer tun ließ: per Tippen ausgeführte Befehle, beendete Prozesse, Antworten auf Rückfragen von KI-Agenten und gedrückte Tasten. Bleibt nur auf diesem Computer; das Telefon kann es nicht lesen.",
      "s.history.clear": "Leeren",
      "s.history.clearAsk": "Den gesamten Aktionsverlauf leeren?",
      "s.history.empty": "Noch nichts.",
      "s.history.all": "Alle",
      "s.history.command": "Befehl",
      "s.history.kill": "Prozess beendet",
      "s.history.approval": "KI-Rückfrage",
      "s.history.shortcut": "Kurzbefehl",
      "w.tapToRun": "Zum Ausführen tippen",
      "w.tapAgain": "Zum Ausführen erneut tippen",
      "w.cmdExpand": "Ganze Ausgabe anzeigen",
      "w.cmdRun": "Ausführen"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "Nur beim Antippen ausführen (nie von selbst)",
      "Ask for a second tap before running": "Vor dem Ausführen ein zweites Tippen verlangen",
      "Stop it after (seconds)": "Abbrechen nach (Sekunden)"
    }
  },
  "fr": {
    "strings": {
      "s.nav.history": "Historique des actions",
      "s.history.lead": "Ce que le téléphone a fait faire à cet ordinateur : commandes lancées d’un appui, processus arrêtés, réponses aux demandes des agents IA et touches pressées. Conservé uniquement sur cet ordinateur ; le téléphone ne peut pas le lire.",
      "s.history.clear": "Effacer",
      "s.history.clearAsk": "Effacer tout l’historique des actions ?",
      "s.history.empty": "Rien pour l’instant.",
      "s.history.all": "Tout",
      "s.history.command": "Commande",
      "s.history.kill": "Processus arrêté",
      "s.history.approval": "Demande d’IA",
      "s.history.shortcut": "Raccourci",
      "w.tapToRun": "Appuyez pour exécuter",
      "w.tapAgain": "Appuyez encore pour exécuter",
      "w.cmdExpand": "Afficher toute la sortie",
      "w.cmdRun": "Exécuter"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "Exécuter seulement à l’appui (jamais tout seul)",
      "Ask for a second tap before running": "Demander un second appui avant d’exécuter",
      "Stop it after (seconds)": "L’arrêter après (secondes)"
    }
  },
  "it": {
    "strings": {
      "s.nav.history": "Cronologia delle azioni",
      "s.history.lead": "Ciò che il telefono ha fatto fare a questo computer: comandi eseguiti con un tocco, processi terminati, risposte alle richieste degli agenti IA e tasti premuti. Resta solo su questo computer; il telefono non può leggerla.",
      "s.history.clear": "Cancella",
      "s.history.clearAsk": "Cancellare tutta la cronologia delle azioni?",
      "s.history.empty": "Ancora niente.",
      "s.history.all": "Tutto",
      "s.history.command": "Comando",
      "s.history.kill": "Processo terminato",
      "s.history.approval": "Richiesta IA",
      "s.history.shortcut": "Scorciatoia",
      "w.tapToRun": "Tocca per eseguire",
      "w.tapAgain": "Tocca di nuovo per eseguire",
      "w.cmdExpand": "Mostra tutto l’output",
      "w.cmdRun": "Esegui"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "Esegui solo al tocco (mai da solo)",
      "Ask for a second tap before running": "Chiedi un secondo tocco prima di eseguire",
      "Stop it after (seconds)": "Interrompilo dopo (secondi)"
    }
  },
  "pt": {
    "strings": {
      "s.nav.history": "Histórico de ações",
      "s.history.lead": "O que o telemóvel fez este computador fazer: comandos executados com um toque, processos terminados, respostas aos pedidos de agentes de IA e teclas premidas. Fica apenas neste computador; o telemóvel não o consegue ler.",
      "s.history.clear": "Limpar",
      "s.history.clearAsk": "Limpar todo o histórico de ações?",
      "s.history.empty": "Ainda nada.",
      "s.history.all": "Tudo",
      "s.history.command": "Comando",
      "s.history.kill": "Processo terminado",
      "s.history.approval": "Pedido de IA",
      "s.history.shortcut": "Atalho",
      "w.tapToRun": "Toque para executar",
      "w.tapAgain": "Toque novamente para executar",
      "w.cmdExpand": "Mostrar toda a saída",
      "w.cmdRun": "Executar"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "Executar apenas ao tocar (nunca sozinho)",
      "Ask for a second tap before running": "Pedir um segundo toque antes de executar",
      "Stop it after (seconds)": "Pará-lo após (segundos)"
    }
  },
  "pt-BR": {
    "strings": {
      "s.nav.history": "Histórico de ações",
      "s.history.lead": "O que o celular fez este computador fazer: comandos executados com um toque, processos encerrados, respostas aos prompts de agentes de IA e teclas pressionadas. Fica apenas neste computador; o celular não consegue ler.",
      "s.history.clear": "Limpar",
      "s.history.clearAsk": "Limpar todo o histórico de ações?",
      "s.history.empty": "Nada ainda.",
      "s.history.all": "Tudo",
      "s.history.command": "Comando",
      "s.history.kill": "Processo encerrado",
      "s.history.approval": "Prompt de IA",
      "s.history.shortcut": "Atalho",
      "w.tapToRun": "Toque para executar",
      "w.tapAgain": "Toque de novo para executar",
      "w.cmdExpand": "Mostrar toda a saída",
      "w.cmdRun": "Executar"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "Executar somente ao tocar (nunca sozinho)",
      "Ask for a second tap before running": "Pedir um segundo toque antes de executar",
      "Stop it after (seconds)": "Interromper após (segundos)"
    }
  },
  "ro": {
    "strings": {
      "s.nav.history": "Istoricul acțiunilor",
      "s.history.lead": "Ce a pus telefonul acest computer să facă: comenzi rulate printr-o atingere, procese încheiate, răspunsuri la solicitările agenților IA și taste apăsate. Se păstrează doar pe acest computer; telefonul nu îl poate citi.",
      "s.history.clear": "Golește",
      "s.history.clearAsk": "Golești tot istoricul acțiunilor?",
      "s.history.empty": "Încă nimic.",
      "s.history.all": "Toate",
      "s.history.command": "Comandă",
      "s.history.kill": "Proces încheiat",
      "s.history.approval": "Solicitare IA",
      "s.history.shortcut": "Scurtătură",
      "w.tapToRun": "Atinge pentru a rula",
      "w.tapAgain": "Atinge din nou pentru a rula",
      "w.cmdExpand": "Arată tot rezultatul",
      "w.cmdRun": "Rulează"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "Rulează doar la atingere (niciodată singură)",
      "Ask for a second tap before running": "Cere o a doua atingere înainte de rulare",
      "Stop it after (seconds)": "Oprește-o după (secunde)"
    }
  },
  "nl": {
    "strings": {
      "s.nav.history": "Actiegeschiedenis",
      "s.history.lead": "Wat de telefoon deze computer liet doen: opdrachten die met een tik zijn uitgevoerd, beëindigde processen, antwoorden op vragen van AI-agents en ingedrukte toetsen. Blijft alleen op deze computer; de telefoon kan het niet lezen.",
      "s.history.clear": "Wissen",
      "s.history.clearAsk": "De hele actiegeschiedenis wissen?",
      "s.history.empty": "Nog niets.",
      "s.history.all": "Alles",
      "s.history.command": "Opdracht",
      "s.history.kill": "Proces beëindigd",
      "s.history.approval": "AI-vraag",
      "s.history.shortcut": "Snelkoppeling",
      "w.tapToRun": "Tik om uit te voeren",
      "w.tapAgain": "Tik nogmaals om uit te voeren",
      "w.cmdExpand": "Hele uitvoer tonen",
      "w.cmdRun": "Uitvoeren"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "Alleen uitvoeren bij tikken (nooit vanzelf)",
      "Ask for a second tap before running": "Vraag om een tweede tik voor het uitvoeren",
      "Stop it after (seconds)": "Stoppen na (seconden)"
    }
  },
  "pl": {
    "strings": {
      "s.nav.history": "Historia działań",
      "s.history.lead": "Co telefon kazał zrobić temu komputerowi: polecenia uruchomione dotknięciem, zakończone procesy, odpowiedzi na pytania agentów AI i naciśnięte klawisze. Przechowywane tylko na tym komputerze; telefon nie może tego odczytać.",
      "s.history.clear": "Wyczyść",
      "s.history.clearAsk": "Wyczyścić całą historię działań?",
      "s.history.empty": "Jeszcze nic.",
      "s.history.all": "Wszystko",
      "s.history.command": "Polecenie",
      "s.history.kill": "Zakończono proces",
      "s.history.approval": "Pytanie AI",
      "s.history.shortcut": "Skrót",
      "w.tapToRun": "Dotknij, aby uruchomić",
      "w.tapAgain": "Dotknij ponownie, aby uruchomić",
      "w.cmdExpand": "Pokaż całe wyjście",
      "w.cmdRun": "Uruchom"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "Uruchamiaj tylko po dotknięciu (nigdy samoczynnie)",
      "Ask for a second tap before running": "Wymagaj drugiego dotknięcia przed uruchomieniem",
      "Stop it after (seconds)": "Zatrzymaj po (sekundy)"
    }
  },
  "ru": {
    "strings": {
      "s.nav.history": "История действий",
      "s.history.lead": "Что телефон заставил сделать этот компьютер: команды, запущенные касанием, завершённые процессы, ответы на запросы ИИ-агентов и нажатые клавиши. Хранится только на этом компьютере; телефон не может её прочитать.",
      "s.history.clear": "Очистить",
      "s.history.clearAsk": "Очистить всю историю действий?",
      "s.history.empty": "Пока ничего нет.",
      "s.history.all": "Все",
      "s.history.command": "Команда",
      "s.history.kill": "Процесс завершён",
      "s.history.approval": "Запрос ИИ",
      "s.history.shortcut": "Ярлык",
      "w.tapToRun": "Коснитесь для запуска",
      "w.tapAgain": "Коснитесь ещё раз для запуска",
      "w.cmdExpand": "Показать весь вывод",
      "w.cmdRun": "Запустить"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "Запускать только по касанию (никогда самостоятельно)",
      "Ask for a second tap before running": "Запрашивать второе касание перед запуском",
      "Stop it after (seconds)": "Остановить через (секунды)"
    }
  },
  "el": {
    "strings": {
      "s.nav.history": "Ιστορικό ενεργειών",
      "s.history.lead": "Τι έβαλε το τηλέφωνο αυτόν τον υπολογιστή να κάνει: εντολές που εκτελέστηκαν με ένα άγγιγμα, διεργασίες που τερματίστηκαν, απαντήσεις σε αιτήματα πρακτόρων ΤΝ και πλήκτρα που πατήθηκαν. Μένει μόνο σε αυτόν τον υπολογιστή· το τηλέφωνο δεν μπορεί να το διαβάσει.",
      "s.history.clear": "Εκκαθάριση",
      "s.history.clearAsk": "Εκκαθάριση όλου του ιστορικού ενεργειών;",
      "s.history.empty": "Τίποτα ακόμη.",
      "s.history.all": "Όλα",
      "s.history.command": "Εντολή",
      "s.history.kill": "Τερματισμός διεργασίας",
      "s.history.approval": "Αίτημα ΤΝ",
      "s.history.shortcut": "Συντόμευση",
      "w.tapToRun": "Αγγίξτε για εκτέλεση",
      "w.tapAgain": "Αγγίξτε ξανά για εκτέλεση",
      "w.cmdExpand": "Εμφάνιση όλης της εξόδου",
      "w.cmdRun": "Εκτέλεση"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "Εκτέλεση μόνο με άγγιγμα (ποτέ από μόνη της)",
      "Ask for a second tap before running": "Ζήτηση δεύτερου αγγίγματος πριν από την εκτέλεση",
      "Stop it after (seconds)": "Διακοπή μετά από (δευτερόλεπτα)"
    }
  },
  "vi": {
    "strings": {
      "s.nav.history": "Lịch sử thao tác",
      "s.history.lead": "Những gì điện thoại đã khiến máy tính này làm: lệnh chạy bằng một lần chạm, tiến trình bị kết thúc, câu trả lời cho yêu cầu của tác nhân AI và phím đã nhấn. Chỉ lưu trên máy tính này; điện thoại không đọc được.",
      "s.history.clear": "Xóa",
      "s.history.clearAsk": "Xóa toàn bộ lịch sử thao tác?",
      "s.history.empty": "Chưa có gì.",
      "s.history.all": "Tất cả",
      "s.history.command": "Lệnh",
      "s.history.kill": "Đã kết thúc tiến trình",
      "s.history.approval": "Yêu cầu của AI",
      "s.history.shortcut": "Phím tắt",
      "w.tapToRun": "Chạm để chạy",
      "w.tapAgain": "Chạm lần nữa để chạy",
      "w.cmdExpand": "Hiện toàn bộ đầu ra",
      "w.cmdRun": "Chạy"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "Chỉ chạy khi chạm (không bao giờ tự chạy)",
      "Ask for a second tap before running": "Yêu cầu chạm lần thứ hai trước khi chạy",
      "Stop it after (seconds)": "Dừng sau (giây)"
    }
  },
  "zh": {
    "strings": {
      "s.nav.history": "操作历史",
      "s.history.lead": "手机让这台电脑做过的事：点按运行的命令、结束的进程、对 AI 代理提示的回答以及按下的按键。仅保存在这台电脑上，手机无法读取。",
      "s.history.clear": "清除",
      "s.history.clearAsk": "清除全部操作历史？",
      "s.history.empty": "暂无内容。",
      "s.history.all": "全部",
      "s.history.command": "命令",
      "s.history.kill": "已结束进程",
      "s.history.approval": "AI 提示",
      "s.history.shortcut": "快捷键",
      "w.tapToRun": "点按运行",
      "w.tapAgain": "再点一次运行",
      "w.cmdExpand": "显示全部输出",
      "w.cmdRun": "运行"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "仅在点按时运行（从不自动运行）",
      "Ask for a second tap before running": "运行前要求再点一次",
      "Stop it after (seconds)": "超过此时间后停止（秒）"
    }
  },
  "zh-Hant": {
    "strings": {
      "s.nav.history": "操作記錄",
      "s.history.lead": "手機讓這台電腦做過的事：點按執行的指令、結束的處理程序、對 AI 代理提示的回答以及按下的按鍵。僅保存在這台電腦上，手機無法讀取。",
      "s.history.clear": "清除",
      "s.history.clearAsk": "要清除全部操作記錄嗎？",
      "s.history.empty": "尚無內容。",
      "s.history.all": "全部",
      "s.history.command": "指令",
      "s.history.kill": "已結束處理程序",
      "s.history.approval": "AI 提示",
      "s.history.shortcut": "捷徑",
      "w.tapToRun": "點按以執行",
      "w.tapAgain": "再點一次以執行",
      "w.cmdExpand": "顯示全部輸出",
      "w.cmdRun": "執行"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "僅在點按時執行（絕不自動執行）",
      "Ask for a second tap before running": "執行前要求再點一次",
      "Stop it after (seconds)": "超過此時間後停止（秒）"
    }
  },
  "ja": {
    "strings": {
      "s.nav.history": "操作履歴",
      "s.history.lead": "スマートフォンからこのコンピューターに行わせた操作: タップで実行したコマンド、終了したプロセス、AI エージェントの確認への回答、押したキー。このコンピューターにのみ保存され、スマートフォンからは読めません。",
      "s.history.clear": "消去",
      "s.history.clearAsk": "操作履歴をすべて消去しますか？",
      "s.history.empty": "まだ何もありません。",
      "s.history.all": "すべて",
      "s.history.command": "コマンド",
      "s.history.kill": "プロセス終了",
      "s.history.approval": "AI の確認",
      "s.history.shortcut": "ショートカット",
      "w.tapToRun": "タップして実行",
      "w.tapAgain": "もう一度タップして実行",
      "w.cmdExpand": "出力をすべて表示",
      "w.cmdRun": "実行"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "タップしたときだけ実行（自動では実行しない）",
      "Ask for a second tap before running": "実行前に 2 回目のタップを求める",
      "Stop it after (seconds)": "この時間で停止（秒）"
    }
  },
  "ko": {
    "strings": {
      "s.nav.history": "작업 기록",
      "s.history.lead": "휴대폰이 이 컴퓨터에 시킨 일: 탭으로 실행한 명령, 종료한 프로세스, AI 에이전트 프롬프트에 대한 응답, 누른 키. 이 컴퓨터에만 보관되며 휴대폰에서는 읽을 수 없습니다.",
      "s.history.clear": "지우기",
      "s.history.clearAsk": "작업 기록을 모두 지울까요?",
      "s.history.empty": "아직 없습니다.",
      "s.history.all": "전체",
      "s.history.command": "명령",
      "s.history.kill": "프로세스 종료",
      "s.history.approval": "AI 프롬프트",
      "s.history.shortcut": "바로가기",
      "w.tapToRun": "탭하여 실행",
      "w.tapAgain": "다시 탭하여 실행",
      "w.cmdExpand": "전체 출력 보기",
      "w.cmdRun": "실행"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "탭할 때만 실행(자동 실행 안 함)",
      "Ask for a second tap before running": "실행 전에 두 번째 탭 요구",
      "Stop it after (seconds)": "이 시간 후 중지(초)"
    }
  },
  "id": {
    "strings": {
      "s.nav.history": "Riwayat tindakan",
      "s.history.lead": "Apa yang dilakukan komputer ini atas perintah ponsel: perintah yang dijalankan dengan ketukan, proses yang diakhiri, jawaban atas permintaan agen AI, dan tombol yang ditekan. Hanya disimpan di komputer ini; ponsel tidak dapat membacanya.",
      "s.history.clear": "Hapus",
      "s.history.clearAsk": "Hapus seluruh riwayat tindakan?",
      "s.history.empty": "Belum ada apa-apa.",
      "s.history.all": "Semua",
      "s.history.command": "Perintah",
      "s.history.kill": "Proses diakhiri",
      "s.history.approval": "Permintaan AI",
      "s.history.shortcut": "Pintasan",
      "w.tapToRun": "Ketuk untuk menjalankan",
      "w.tapAgain": "Ketuk lagi untuk menjalankan",
      "w.cmdExpand": "Tampilkan seluruh keluaran",
      "w.cmdRun": "Jalankan"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "Jalankan hanya saat diketuk (tidak pernah otomatis)",
      "Ask for a second tap before running": "Minta ketukan kedua sebelum menjalankan",
      "Stop it after (seconds)": "Hentikan setelah (detik)"
    }
  },
  "th": {
    "strings": {
      "s.nav.history": "ประวัติการทำงาน",
      "s.history.lead": "สิ่งที่โทรศัพท์สั่งให้คอมพิวเตอร์เครื่องนี้ทำ: คำสั่งที่รันด้วยการแตะ โปรเซสที่ถูกปิด คำตอบต่อคำขอของเอเจนต์ AI และปุ่มที่กด เก็บไว้ในคอมพิวเตอร์เครื่องนี้เท่านั้น โทรศัพท์อ่านไม่ได้",
      "s.history.clear": "ล้าง",
      "s.history.clearAsk": "ล้างประวัติการทำงานทั้งหมดหรือไม่",
      "s.history.empty": "ยังไม่มีรายการ",
      "s.history.all": "ทั้งหมด",
      "s.history.command": "คำสั่ง",
      "s.history.kill": "ปิดโปรเซสแล้ว",
      "s.history.approval": "คำขอของ AI",
      "s.history.shortcut": "ทางลัด",
      "w.tapToRun": "แตะเพื่อรัน",
      "w.tapAgain": "แตะอีกครั้งเพื่อรัน",
      "w.cmdExpand": "แสดงผลลัพธ์ทั้งหมด",
      "w.cmdRun": "รัน"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "รันเมื่อแตะเท่านั้น (ไม่รันเอง)",
      "Ask for a second tap before running": "ขอให้แตะครั้งที่สองก่อนรัน",
      "Stop it after (seconds)": "หยุดหลังจาก (วินาที)"
    }
  },
  "uk": {
    "strings": {
      "s.nav.history": "Історія дій",
      "s.history.lead": "Що телефон змусив зробити цей комп’ютер: команди, запущені дотиком, завершені процеси, відповіді на запити ШІ-агентів і натиснуті клавіші. Зберігається лише на цьому комп’ютері; телефон не може її прочитати.",
      "s.history.clear": "Очистити",
      "s.history.clearAsk": "Очистити всю історію дій?",
      "s.history.empty": "Поки що нічого.",
      "s.history.all": "Усі",
      "s.history.command": "Команда",
      "s.history.kill": "Процес завершено",
      "s.history.approval": "Запит ШІ",
      "s.history.shortcut": "Ярлик",
      "w.tapToRun": "Торкніться, щоб запустити",
      "w.tapAgain": "Торкніться ще раз, щоб запустити",
      "w.cmdExpand": "Показати весь вивід",
      "w.cmdRun": "Запустити"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "Запускати лише після дотику (ніколи самостійно)",
      "Ask for a second tap before running": "Вимагати другий дотик перед запуском",
      "Stop it after (seconds)": "Зупинити через (секунди)"
    }
  },
  "hi": {
    "strings": {
      "s.nav.history": "कार्रवाई इतिहास",
      "s.history.lead": "फ़ोन ने इस कंप्यूटर से क्या करवाया: टैप से चलाए गए कमांड, बंद की गई प्रक्रियाएँ, एआई एजेंटों के अनुरोधों के उत्तर और दबाई गई कुंजियाँ। यह केवल इसी कंप्यूटर पर रहता है; फ़ोन इसे पढ़ नहीं सकता।",
      "s.history.clear": "साफ़ करें",
      "s.history.clearAsk": "पूरा कार्रवाई इतिहास साफ़ करें?",
      "s.history.empty": "अभी कुछ नहीं।",
      "s.history.all": "सभी",
      "s.history.command": "कमांड",
      "s.history.kill": "प्रक्रिया बंद की गई",
      "s.history.approval": "एआई अनुरोध",
      "s.history.shortcut": "शॉर्टकट",
      "w.tapToRun": "चलाने के लिए टैप करें",
      "w.tapAgain": "चलाने के लिए फिर टैप करें",
      "w.cmdExpand": "पूरा आउटपुट दिखाएँ",
      "w.cmdRun": "चलाएँ"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "केवल टैप करने पर चलाएँ (अपने आप कभी नहीं)",
      "Ask for a second tap before running": "चलाने से पहले दूसरा टैप माँगें",
      "Stop it after (seconds)": "इसके बाद रोकें (सेकंड)"
    }
  },
  "cs": {
    "strings": {
      "s.nav.history": "Historie akcí",
      "s.history.lead": "Co telefon přiměl tento počítač udělat: příkazy spuštěné klepnutím, ukončené procesy, odpovědi na dotazy agentů AI a stisknuté klávesy. Uchovává se jen v tomto počítači; telefon ji číst nemůže.",
      "s.history.clear": "Vymazat",
      "s.history.clearAsk": "Vymazat celou historii akcí?",
      "s.history.empty": "Zatím nic.",
      "s.history.all": "Vše",
      "s.history.command": "Příkaz",
      "s.history.kill": "Proces ukončen",
      "s.history.approval": "Dotaz AI",
      "s.history.shortcut": "Zkratka",
      "w.tapToRun": "Klepnutím spustíte",
      "w.tapAgain": "Dalším klepnutím spustíte",
      "w.cmdExpand": "Zobrazit celý výstup",
      "w.cmdRun": "Spustit"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "Spouštět jen po klepnutí (nikdy samo)",
      "Ask for a second tap before running": "Před spuštěním vyžadovat druhé klepnutí",
      "Stop it after (seconds)": "Zastavit po (sekundy)"
    }
  },
  "ar": {
    "strings": {
      "s.nav.history": "سجل الإجراءات",
      "s.history.lead": "ما جعل الهاتفُ هذا الحاسوبَ يفعله: أوامر شُغّلت بنقرة، وعمليات أُنهيت، وإجابات عن طلبات وكلاء الذكاء الاصطناعي، ومفاتيح ضُغطت. يُحفظ على هذا الحاسوب فقط؛ ولا يستطيع الهاتف قراءته.",
      "s.history.clear": "مسح",
      "s.history.clearAsk": "مسح سجل الإجراءات كله؟",
      "s.history.empty": "لا شيء بعد.",
      "s.history.all": "الكل",
      "s.history.command": "أمر",
      "s.history.kill": "أُنهيت عملية",
      "s.history.approval": "طلب ذكاء اصطناعي",
      "s.history.shortcut": "اختصار",
      "w.tapToRun": "انقر للتشغيل",
      "w.tapAgain": "انقر مرة أخرى للتشغيل",
      "w.cmdExpand": "عرض الناتج كله",
      "w.cmdRun": "تشغيل"
    },
    "catalog": {
      "Run only when tapped (never by itself)": "التشغيل عند النقر فقط (لا يعمل تلقائيًا أبدًا)",
      "Ask for a second tap before running": "طلب نقرة ثانية قبل التشغيل",
      "Stop it after (seconds)": "إيقافه بعد (ثوانٍ)"
    }
  }
}));
