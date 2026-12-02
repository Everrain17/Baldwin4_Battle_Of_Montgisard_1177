from pathlib import Path
import numpy as np
import pandas as pd
import matplotlib.pyplot as plt

# Настройка шрифтов с поддержкой кириллицы
plt.rcParams["font.sans-serif"] = ["DejaVu Sans", "Arial", "Segoe UI"]
plt.rcParams["axes.unicode_minus"] = False


def find_latest_results_dir() -> Path:
    base_dir = Path(__file__).resolve().parent
    mc_root = base_dir / "MonteCarlo_Results"

    if mc_root.exists():
        subfolders = [p for p in mc_root.iterdir() if p.is_dir() and (p / "montecarlo_runs.csv").exists()]
        if subfolders:
            # Берём самую свежую папку по имени/времени создания
            latest = sorted(subfolders, key=lambda p: p.name)[-1]
            return latest

    if (base_dir / "montecarlo_runs.csv").exists():
        return base_dir

    raise FileNotFoundError(
        "Не найдены файлы montecarlo_runs.csv и montecarlo_summary.csv ни в папке MonteCarlo_Results, ни в корне проекта."
    )


def main():
    results_dir = find_latest_results_dir()
    runs_path = results_dir / "montecarlo_runs.csv"
    summary_path = results_dir / "montecarlo_summary.csv"

    print("=" * 80)
    print(f"АНАЛИЗ ДАННЫХ МОНТЕ-КАРЛО ИЗ ПАПКИ:\n{results_dir}")
    print("=" * 80)

    runs = pd.read_csv(runs_path, sep=";")
    summary = pd.read_csv(summary_path, sep=";")

    runs["CrusadersTotalDead"] = runs["CrusadersCombatDead"] + runs["CrusadersEnvDead"]
    runs["AyyubidsTotalDead"] = (
        runs["AyyubidsCombatDead"]
        + runs["AyyubidsCrushDead"]
        + runs["AyyubidsDrowned"]
        + runs["AyyubidsColdDead"]
    )

    # 1. Вывод сводной таблицы в консоль
    print("\n--- СВОДНАЯ СТАТИСТИКА ПО ПОГОДНЫМ УСЛОВИЯМ ---")
    for weather, grp in runs.groupby("Weather", sort=False):
        n = len(grp)
        fled_pct = (grp["Outcome"] == "SaladinFled_Historical").mean() * 100
        killed_pct = (grp["Outcome"] == "SaladinKilled_TotalRout").mean() * 100
        baldwin_loss_pct = (grp["Outcome"] == "BaldwinKilled_CrusaderLoss").mean() * 100

        print(f"\nПогода: {weather} (N = {n} прогонов)")
        print(f"  • Историческое бегство Саладина : {fled_pct:.1f}%")
        print(f"  • Гибель Саладина в кольце/погоне: {killed_pct:.1f}%")
        print(f"  • Поражение крестоносцев        : {baldwin_loss_pct:.1f}%")
        print(
            f"  • Потери Балдуина IV (средн./мед.): "
            f"{grp['CrusadersTotalDead'].mean():.1f} / {grp['CrusadersTotalDead'].median():.0f} чел."
        )
        print(
            f"  • Потери Саладина    (средн./мед.): "
            f"{grp['AyyubidsTotalDead'].mean():.0f} / {grp['AyyubidsTotalDead'].median():.0f} чел. "
            f"(бой: {grp['AyyubidsCombatDead'].mean():.0f}, "
            f"давка: {grp['AyyubidsCrushDead'].mean():.0f}, "
            f"вода: {grp['AyyubidsDrowned'].mean():.0f}, "
            f"холод: {grp['AyyubidsColdDead'].mean():.0f})"
        )

    weathers = [w for w in ["AutumnRain", "Clear"] if w in runs["Weather"].unique()]
    weather_labels = {
        "AutumnRain": "Осенний ливень\n(25 ноября 1177 г.)",
        "Clear": "Ясная погода\n(контрфактический сценарий)",
    }

    # =========================================================================
    # ГРАФИК 1: Структура потерь армии Саладина (Stacked Bar Chart)
    # =========================================================================
    fig1, ax1 = plt.subplots(figsize=(9, 5.5), dpi=130)
    combat = [runs[runs["Weather"] == w]["AyyubidsCombatDead"].mean() for w in weathers]
    crush = [runs[runs["Weather"] == w]["AyyubidsCrushDead"].mean() for w in weathers]
    drown = [runs[runs["Weather"] == w]["AyyubidsDrowned"].mean() for w in weathers]
    cold = [runs[runs["Weather"] == w]["AyyubidsColdDead"].mean() for w in weathers]

    x = np.arange(len(weathers))
    width = 0.44

    ax1.bar(x, combat, width, label="Ближний бой (мечи, копья, таран)", color="#c0392b")
    ax1.bar(x, crush, width, bottom=combat, label="Давка при панике на переправе", color="#e67e22")
    b3 = np.add(combat, crush)
    ax1.bar(x, drown, width, bottom=b3, label="Утопление в русле реки (вади)", color="#2980b9")
    b4 = np.add(b3, drown)
    ax1.bar(x, cold, width, bottom=b4, label="Переохлаждение и истощение", color="#7f8c8d")

    totals = np.add(b4, cold)
    for i, total in enumerate(totals):
        ax1.text(
            x[i],
            total + 260,
            f"Всего: {total:,.0f} чел.".replace(",", " "),
            ha="center",
            fontweight="bold",
            fontsize=11,
        )

    ax1.set_ylabel("Средние потери армии Айюбидов (чел.)", fontsize=11)
    ax1.set_title("Структура потерь армии Саладина в зависимости от погоды", fontsize=12.5, fontweight="bold", pad=14)
    ax1.set_xticks(x)
    ax1.set_xticklabels([weather_labels.get(w, w) for w in weathers], fontsize=11)
    ax1.set_ylim(0, max(totals) * 1.16)
    ax1.grid(axis="y", linestyle="--", alpha=0.4)
    ax1.legend(loc="upper right", frameon=True)
    fig1.tight_layout()
    fig1.savefig(results_dir / "chart1_loss_breakdown.png", dpi=300)

    # =========================================================================
    # ГРАФИК 2: Вероятности исходов сражения (с 95% доверительным интервалом)
    # =========================================================================
    fig2, ax2 = plt.subplots(figsize=(9.5, 5.2), dpi=130)
    outcome_meta = [
        ("SaladinFled_Historical", "Историческое бегство\nСаладина"),
        ("SaladinKilled_TotalRout", "Гибель Саладина\nв кольце / погоне"),
        ("BaldwinKilled_CrusaderLoss", "Поражение армии\nБалдуина IV"),
    ]

    x2 = np.arange(len(outcome_meta))
    w_bar = 0.34
    palette = {"AutumnRain": ("Осенний ливень", "#2c3e50"), "Clear": ("Ясная погода", "#27ae60")}

    for idx, w in enumerate(weathers):
        sub = summary[summary["Weather"] == w].set_index("Outcome")
        probs, err_low, err_high = [], [], []
        for code, _ in outcome_meta:
            if code in sub.index:
                p = float(sub.loc[code, "ProbabilityPct"])
                low = float(sub.loc[code, "CI95_LowPct"])
                high = float(sub.loc[code, "CI95_HighPct"])
            else:
                p, low, high = 0.0, 0.0, 0.0
            probs.append(p)
            err_low.append(max(0.0, p - low))
            err_high.append(max(0.0, high - p))

        offset = -w_bar / 2 if idx == 0 else w_bar / 2
        label_name, color = palette.get(w, (w, "#34495e"))
        bars = ax2.bar(
            x2 + offset,
            probs,
            w_bar,
            yerr=[err_low, err_high],
            capsize=5,
            label=label_name,
            color=color,
            alpha=0.92,
        )
        for bar, p, eh in zip(bars, probs, err_high):
            ax2.text(
                bar.get_x() + bar.get_width() / 2,
                p + eh + 2.2,
                f"{p:.1f}%",
                ha="center",
                fontsize=10,
                fontweight="bold",
            )

    ax2.set_ylabel("Вероятность исхода (%)", fontsize=11)
    ax2.set_title("Распределение исходов битвы при Монжизаре (Монте-Карло)", fontsize=12.5, fontweight="bold", pad=14)
    ax2.set_xticks(x2)
    ax2.set_xticklabels([title for _, title in outcome_meta], fontsize=10.5)
    ax2.set_ylim(0, 105)
    ax2.grid(axis="y", linestyle="--", alpha=0.4)
    ax2.legend(frameon=True)
    fig2.tight_layout()
    fig2.savefig(results_dir / "chart2_outcomes_probability.png", dpi=300)

    # =========================================================================
    # ГРАФИК 3: Потери по каждому Seed (покадровое сравнение прогонов)
    # =========================================================================
    fig3, (ax3_top, ax3_bot) = plt.subplots(2, 1, figsize=(10, 6.5), dpi=130, sharex=True)

    for w in weathers:
        sub = runs[runs["Weather"] == w].sort_values("Seed")
        label_name, color = palette.get(w, (w, "#34495e"))
        ax3_top.plot(sub["Seed"], sub["AyyubidsTotalDead"], marker="o", linewidth=2, label=label_name, color=color)
        ax3_bot.plot(sub["Seed"], sub["CrusadersTotalDead"], marker="s", linewidth=2, label=label_name, color=color)

    ax3_top.set_ylabel("Потери Саладина (чел.)", fontsize=10.5)
    ax3_top.set_title("Сравнение потерь обеих армий по контрольным Seed", fontsize=12.5, fontweight="bold", pad=12)
    ax3_top.grid(True, linestyle="--", alpha=0.4)
    ax3_top.legend(frameon=True)

    ax3_bot.set_ylabel("Потери Балдуина IV (чел.)", fontsize=10.5)
    ax3_bot.set_xlabel("RandomSeed симуляции", fontsize=11)
    ax3_bot.grid(True, linestyle="--", alpha=0.4)
    ax3_bot.legend(frameon=True)

    fig3.tight_layout()
    fig3.savefig(results_dir / "chart3_seed_comparison.png", dpi=300)

    print(f"\nГрафики в высоком качестве (300 DPI) сохранены в:\n{results_dir}")
    print("Открываю окна с графиками на экране...")
    plt.show()


if __name__ == "__main__":
    main()
