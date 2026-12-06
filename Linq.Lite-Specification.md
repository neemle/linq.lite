# Linq.Lite

## Технічне завдання та пропозиція реалізації

**Проєкт:** Neemle / Linq.Lite  
**Версія документа:** 1.0-draft  
**Дата:** 2026-12-05  
**Ціль:** production-grade компілятор LINQ для .NET 10+  
**Статус:** специфікація для реалізації; не опис уже реалізованої бібліотеки.  
**Робоча ліцензія:** MIT (пропозиція).

> Write standard LINQ. Execute compiled queries. Zero unnecessary allocations. Correctness first.

Документ складається з двох частин. Частина I визначає функціональні вимоги та критерії приймання. Частина II — рекомендовану архітектуру, механізм компіляції, структуру коду, ризики та план виконання. Вимоги Soft/Strict, підтримка IQueryable з першої версії та zero-allocation є фундаментальними. Решта технічних рішень у частині II є пропозицією, яку можна замінити без зміни зовнішнього контракту.

## Зміст

- [Частина I. Технічне завдання](#частина-i-технічне-завдання)
  - [1. Мета і межі](#1-мета-і-межі)
  - [2. Режими роботи](#2-режими-роботи)
  - [3. Покриття API](#3-покриття-api)
  - [4. Джерела, композиція та виконання](#4-джерела-композиція-та-виконання)
  - [5. IQueryable та провайдери](#5-iqueryable-та-провайдери)
  - [6. Контракт алокацій](#6-контракт-алокацій)
  - [7. Семантика та безпека](#7-семантика-та-безпека)
  - [8. Інтеграція та діагностика](#8-інтеграція-та-діагностика)
  - [9. Вимоги до розширюваності](#9-вимоги-до-розширюваності)
  - [10. Приймання та Definition of Done](#10-приймання-та-definition-of-done)
- [Частина II. Пропозиція реалізації](#частина-ii-пропозиція-реалізації)
  - [11. Архітектурне рішення](#11-архітектурне-рішення)
  - [12. Build pipeline](#12-build-pipeline)
  - [13. IR і семантичний аналіз](#13-ir-і-семантичний-аналіз)
  - [14. Оптимізатор](#14-оптимізатор)
  - [15. Генерація коду та runtime](#15-генерація-коду-та-runtime)
  - [16. Async та PLINQ](#16-async-та-plinq)
  - [17. Реалізація IQueryable](#17-реалізація-iqueryable)
  - [18. SDK розширень](#18-sdk-розширень)
  - [19. Структура репозиторію](#19-структура-репозиторію)
  - [20. Тестова інфраструктура](#20-тестова-інфраструктура)
  - [21. Продуктивність і вимірювання](#21-продуктивність-і-вимірювання)
  - [22. План реалізації](#22-план-реалізації)
  - [23. Ризики й архітектурні рішення](#23-ризики-й-архітектурні-рішення)
  - [24. Технічні джерела](#24-технічні-джерела)

---

# Частина I. Технічне завдання

## 1. Мета і межі

### FR-001. Призначення

Створити компілятор, який на етапі збірки аналізує стандартний C# LINQ, формує план виконання та генерує оптимізований типізований код. Еталон швидкості — якісний ручний C#, а еталон коректності — оригінальний запит на відповідній версії .NET або документований контракт конкретного провайдера.

Це не альтернативний LINQ API, не ORM, не нова мова запитів і не runtime JIT-компілятор. Linq.Lite повинен працювати зі звичайними викликами `System.Linq`, зокрема extension syntax, static syntax та query comprehension syntax.

### FR-002. Принципи

1. Correctness first: не застосовувати трансформації без обґрунтування їх коректності.
2. Compile-time first: аналіз, вибір алгоритму та генерація коду виконуються до запуску програми.
3. Zero unnecessary allocations: не створювати об'єкти інфраструктури запиту, якщо їх можна усунути без зміни поведінки.
4. Provider agnostic: IQueryable не залежить від EF Core; його підтримка є обов'язковою з першої версії.
5. Transparent adoption: встановлення пакета в Soft не потребує переписування коду.
6. Strict enforcement: у Strict немає прихованого fallback.
7. AOT first: жодної обов'язкової runtime-генерації коду або dynamic loading.
8. Deterministic builds: однакові вхідні дані та toolchain мають давати однаковий результат.
9. Безпечна пам'ять, обмежені ресурси, ізольований стан виконання.
10. Нуль сторонніх обов'язкових runtime-залежностей ядра. Build-time залежності, BCL та залежності опціональних provider adapters до цієї заборони не належать.

### FR-003. Платформи

- Базовий TFM: `net10.0`; C# 14 або пізніший стабільний для конкретного SDK.
- .NET 11+ — за окремою матрицею сумісності та тестами; новий TFM не оголошувати підтриманим автоматично.
- Windows, Linux, macOS; x64, ARM64 на підтримуваних .NET комбінаціях.
- JIT, trimming та NativeAOT для ядра і власних підтримуваних шляхів виконання. Сторонній провайдер не успадковує AOT-сумісність автоматично.
- SDK-style C# projects: застосунки, бібліотеки, test projects, multi-targeting, solution builds, `dotnet build`, `dotnet test`, `dotnet publish`.
- VB.NET/F#, старі формати проєктів і runtime IL weaving не є обов'язковими для v1.0.

### FR-004. Межа відповідальності

Не змінювати алгоритмічну поведінку сторонніх DLL, не замінювати реалізацію БД, не створювати SQL-діалекти в ядрі, не виконувати довільний користувацький код на етапі компіляції. Не оптимізувати послідовний LINQ через неявне розпаралелювання.

## 2. Режими роботи

### FR-010. Рівно два режими

| Ситуація | Soft (default) | Strict |
|---|---|---|
| Запит коректно компілюється | Згенерований код | Згенерований код |
| Не підтримано перевантаження | Оригінальний запит + причина у звіті | Build error |
| Не доведено семантичну еквівалентність | Оригінальний запит | Build error |
| Невідомий IQueryable provider | Оригінальний запит | Build error |
| Неможливо усунути зайву інфраструктурну алокацію | Оригінальний запит | Build error |
| Неможливо проаналізувати композицію | Оригінальний запит | Build error |
| Необхідна алокація результату або стану за контрактом | Дозволена, класифікована | Дозволена, класифікована |
| Внутрішня помилка компілятора | Відкинути неперевірене перетворення; якщо аудит неповний — помилка збірки | Build error |

Обидва режими використовують ідентичні правила оптимізації. Strict не дає дозволу на більш агресивні або менш безпечні трансформації. Не створювати третій режим, окремі режими allocation policy або runtime fallback policy.

### FR-011. Атомарність трансформації

Запит — максимальна зв'язана область побудови та споживання LINQ, для якої компілятор може визначити межі, життєвий цикл і залежності. Для запитів зі спільним станом або escaping values область охоплює всі пов'язані використання, необхідні для безпечної трансформації.

- Soft: якщо оптимізація області не доведена, область залишається в оригінальному вигляді. Інші незалежні області можуть бути оптимізовані.
- Strict: заборонено залишати неоптимізовані LINQ-операції всередині області, у тому числі приховано викликати оригінальний `Enumerable` / `Queryable` як універсальний fallback.
- Дозволено використання BCL-примітивів (наприклад `Array.Copy`, `Array.Sort`, `HashSet<T>`) як частини перевіреного алгоритму, а також формально визначених provider primitives.
- Runtime-dispatch на кілька **заздалегідь скомпільованих** реалізацій допустимий в обох режимах, якщо кожна гілка задовольняє контракт; SIMD/scalar dispatch є типовим прикладом.

### FR-012. Підключення

Після публікації NuGet-пакета:

```bash
dotnet add package Linq.Lite
```

Soft має працювати без додаткових `using`, атрибутів, змін public API, перейменування методів або `.AsValueEnumerable()`.

Strict вмикається на рівні проєкту чи solution через MSBuild:

```xml
<Project>
  <PropertyGroup>
    <LinqLiteMode>Strict</LinqLiteMode>
  </PropertyGroup>
</Project>
```

Цей фрагмент можна використати як `Directory.Build.props`. Невідоме значення властивості — помилка конфігурації. Режим не може змінюватися у runtime. Усі конфігурації Debug/Release, build/test/publish використовують той самий обраний режим.

### FR-013. Область Strict

Контролювати прямі та статично ідентифіковані LINQ-виклики у C# compilation, включно з локальними функціями, lambdas, query syntax, partial types, generic methods, top-level statements, кодом source generators та статично встановленими method groups/aliases.

Код у скомпільованих зовнішніх DLL, BCL, динамічно завантажених assemblies та довільний код, який виникає після build, не входить до повного контролю. Виявлені непрозорі шляхи, які представляють відомий LINQ-запит, але не можуть бути перевірені, мають отримати діагностику. Не обіцяти виявлення довільної прихованої рефлексії або виклику LINQ у будь-якому сторонньому методі.

Проєкт із Strict не отримує статус перевіреного, якщо не перевірено остаточний compilation або якщо частина джерел недоступна механізму компіляції. Діагностики Strict не можна зробити warning через звичайне придушення analyzer diagnostics; фінальний MSBuild gate є обов'язковим.

## 3. Покриття API

### FR-020. Повний каталог

Підтримати всі публічні оператори та перевантаження цільових версій `System.Linq.Enumerable`, `System.Linq.Queryable`, `System.Linq.AsyncEnumerable` та `System.Linq.ParallelEnumerable`. Для кожного підпису має існувати запис у versioned manifest: типи аргументів, семантика, constraints, підтримувані джерела, lowering strategy, умови відмови, тести.

Повне покриття API означає, що немає невідомих або випадково пропущених підписів. Не означає математично неможливої компіляції кожної довільної комбінації. Поширені стандартні сценарії кожної сім'ї операторів мають отримати реальний оптимізований шлях; суцільний fallback на оператор не вважається реалізацією.

Нижче — орієнтовний каталог, не заміна автоматично сформованого списку конкретного TFM.

| Сім'я | Оператори / варіанти |
|---|---|
| Filtering | Where, OfType |
| Projection | Select, SelectMany; indexed overloads |
| Quantification | Any, All, Contains |
| Aggregation | Count, LongCount, TryGetNonEnumeratedCount, Sum, Average, Min, Max, MinBy, MaxBy, Aggregate, AggregateBy, CountBy |
| Element | First, Last, Single, ElementAt та OrDefault-перевантаження |
| Partitioning | Skip, Take, SkipLast, TakeLast, SkipWhile, TakeWhile, Chunk; Index/Range variants |
| Ordering | Order, OrderDescending, OrderBy, OrderByDescending, ThenBy, ThenByDescending, Reverse, Shuffle |
| Set | Distinct, DistinctBy, Union, UnionBy, Intersect, IntersectBy, Except, ExceptBy |
| Grouping / joins | GroupBy, ToLookup, Join, GroupJoin, LeftJoin, RightJoin — де доступно у відповідному API |
| Combination | Concat, Append, Prepend, Zip, DefaultIfEmpty |
| Generation | Empty, Range, Repeat |
| Conversion | Cast, AsEnumerable, AsQueryable, ToArray, ToList, ToDictionary, ToHashSet |
| Equality | SequenceEqual |
| Parallel | AsParallel, AsSequential, AsOrdered, AsUnordered, WithCancellation, WithDegreeOfParallelism, WithExecutionMode, WithMergeOptions та інші доступні PLINQ operators |
| Async | Сім'ї операторів, доступні в AsyncEnumerable цільового TFM, включно з async delegates і cancellation overloads |

Обов'язково: overloads з `IEqualityComparer<T>`, `IComparer<T>`, `null`, nullable value types, explicit default, `Index`, `Range`, generic constraints, індексованими предикатами та selectors. Методи з однаковою назвою в сторонніх типах не повинні помилково ідентифікуватися як LINQ.

### FR-021. Мовні конструкції

Підтримати extension methods, static calls, query comprehensions (`from`, `where`, `let`, `join`, `orderby`, `group`, `select`, `into`), nested queries, generic methods, method groups, local functions, lambdas з блоком та expression-bodied members. Не змінювати overload resolution, implicit conversions, generic inference, nullable analysis та checked context.

## 4. Джерела, композиція та виконання

### FR-030. Джерела

| Джерело | Обов'язкова поведінка |
|---|---|
| T[], List<T> | Оптимізовані шляхи, де спостережувана семантика це дозволяє |
| Багатовимірні масиви | Через наявні стандартні enumeration/cast контракти; без вигаданого generic API |
| Dictionary, HashSet | Збереження контракту перебирання, comparers, поведінки при модифікації |
| IEnumerable<T>, IEnumerable | Спеціалізація конкретного типу, коли відомий; коректний enumerator path і Dispose |
| IQueryable<T> | Provider-aware compilation, окремий контракт семантики |
| IAsyncEnumerable<T> | Async streaming, cancellation, DisposeAsync |
| Span/ReadOnlySpan | Спеціалізований opt-in API, не порушувати ref safety |
| Memory/ReadOnlyMemory | Без зайвого копіювання; коректні lifetime rules |
| Immutable, Frozen, concurrent collections | Зберігати оригінальну semantics та iteration behavior |
| string | Символи UTF-16 згідно з наявним API, не Unicode grapheme reinterpretation |
| Custom / single-use / infinite sequences | Не вимагати повторного проходу, не матеріалізувати без потреби |

Окремі Span/Memory extensions дозволені там, де стандартний LINQ не має відповідного API; їх namespace та контракти не повинні ламати існуючі overloads. Span не можна захоплювати в heap або переносити через `await`/`yield` усупереч C# lifetime rules.

### FR-031. Динамічна композиція

Підтримати статично аналізовані варіанти композиції через branches, switches, loops з доведеною структурою, локальні змінні, локальні функції, параметризовані predicates, generic methods. Згенеровані плани можуть бути умовними; не вимагати знання значень усіх параметрів при build.

Якщо структура запиту необмежено залежить від runtime-даних, потрібне доведення еквівалентності конкретного статично згенерованого механізму. За його відсутності — Soft fallback або Strict error. Довільна runtime-компіляція не є способом виконання цього пункту.

### FR-032. Міжпроцедурний і міжпроєктний аналіз

Виконувати аналіз через межі методів та власних проєктів, коли джерело або версіоновані семантичні метадані доступні. Зберігати публічні сигнатури та ABI, віртуальний dispatch, exception order і side effects. Не припускати closed-world для virtual/interface calls без доказів. Зовнішні збірки без контрактів — непрозорі.

### FR-033. Deferred execution

Не переносити перебирання на етап створення запиту, не змінювати момент validation, не порушувати повторне або одноразове перебирання, захоплення змінних за посиланням, незалежність enumerators, cancellation та звільнення ресурсів. Для запиту, що виходить за межі області аналізу, зберігати публічний контракт та необхідний стан. Якщо це неможливо, застосувати правила режиму.

### FR-034. Async

Повноцінна підтримка AsyncEnumerable у v1, включно з `ValueTask`, cancellation, async predicates/selectors, short-circuit, backpressure і `DisposeAsync`. Не використовувати sync-over-async та не запускати паралельні `MoveNextAsync()` на одному enumerator без явного контракту. Не обіцяти нульовий heap для довільного реального asynchronous suspension.

### FR-035. PLINQ

Підтримати явні parallel queries з v1. Зберігати ordering, merge semantics, cancellation, exception wrapping, degrees of parallelism, comparer semantics і обмеження PLINQ. Не перетворювати звичайний LINQ на PLINQ неявно. Допускаються необхідні алокації partitioning, планування, результатів і стану worker threads; їх класифікувати та вимірювати.

## 5. IQueryable та провайдери

### FR-040. First-class support

`IQueryable<T>` є рівноправною частиною першої версії. Не відкладати до v2. Потрібні frontend для статичного LINQ, аналіз Expression Trees, власний in-memory provider, provider SDK та реальна інтеграція з ORM.Lite. EF Core, LINQ to DB та MongoDB — обов'язкові цілі сумісності й адаптерів v1; без гарантії оптимізації всіх їхніх можливостей.

| Провайдер | Мінімальний результат v1 |
|---|---|
| Linq.Lite InMemory | Повноцінний build-time execution plan, пряме типізоване виконання для підтримуваних запитів |
| BCL AsQueryable на in-memory джерелах | Оптимізація за доведеного походження, якщо provider/Expression identity не спостерігаються або збережені |
| ORM.Lite | Власний контракт precompiled plans, типізовані параметри, інтеграційні тести з реальним backend |
| EF Core | Версіонований адаптер, реальні precompiled paths, compatibility/fallback tests |
| LINQ to DB | Версіонований адаптер, реальні precompiled paths, compatibility/fallback tests |
| MongoDB | Версіонований адаптер, реальні precompiled paths, compatibility/fallback tests |
| Custom IQueryProvider | SDK, reference adapter, contract tests |
| Невідомий або непідтримуваний provider | Soft: оригінальний запит; Strict: build error |

Для кожного іменованого адаптера v1 потрібен опублікований capability manifest, перевірений на конкретних версіях, та щонайменше один справжній compiled filtering/projection/terminal сценарій. Заглушка, яка просто передає вихідний Expression Tree у провайдер, не є оптимізованим шляхом Strict. Якщо публічний API конкретного провайдера не дозволяє виконати такий контракт, це блокер відповідної заявленої функції v1, а не привід оголосити її реалізованою.

### FR-041. Заборонені зміни

- Не виконувати запит під час збірки, не підключатися до production БД.
- Не матеріалізувати IQueryable раніше, не переносити обчислення на клієнт без явного переходу в оригіналі.
- Не змінювати transaction, connection, query tracking, identity resolution, loading behavior, global filters, provider hints, параметризацію, retry behavior, isolation, timeout або cancellation.
- Не створювати повторні запити до БД; не відкидати спостережувані provider hooks.
- Не замінювати довільний `IQueryProvider` без доказу або явно документованого opt-in контракту.
- Не припускати еквівалентність SQL і CLR для NULL, collation, decimal, floating-point, timezone, ordering та functions.

### FR-042. Контракт провайдера

Провайдер має явно повідомляти про підтримувані оператори та overloads, версії, типи, null semantics, comparison/collation, parameterization, ordering, arithmetic, streaming, async, cancellation, plan lifetime, allocation ownership і можливість виконувати build-time plans. Якщо тип провайдера або його семантична конфігурація невідомі на етапі build, Strict дозволяє лише доказовий dispatch серед усіх припустимих compiled paths; невідомий шлях неприпустимий.

## 6. Контракт алокацій

### NFR-001. Zero-allocation by design

Мета: 0 B додаткових керованих heap-алокацій на кожне виконання оптимізованого запиту, де алгоритм і публічний контракт дозволяють це. Не приховувати алокації в кешах, пулах, thread-local state чи native allocations. Звіт повинен чітко розрізняти warm і cold behavior.

Абсолютний zero heap для всього `System.Linq` несумісний зі стандартним API: `ToArray()` повертає масив, escaping `IEnumerable<T>`/`IQueryable<T>` може потребувати об'єктного стану, сортування та групування можуть потребувати пам'яті. Пропоноване узгоджене трактування — zero **unnecessary** allocations; усі винятки нижче мають бути явними, а не загальним дозволом на алокації.

| Клас | Приклад | Політика |
|---|---|---|
| Infrastructure | Iterator chains, expression nodes для статичного плану, boxing, closures, runtime plan objects | Усувати в compiled path. Якщо зайва алокація залишається — Soft fallback / Strict error |
| Result | Новий масив, List, Dictionary, grouping result | Необхідні за API; дозволено, мінімізувати |
| Escaping state | Об'єкт для deferred query, який повертається через interface | Дозволено лише якщо необхідний для ABI, lifetime або observable identity; мінімізувати |
| Algorithm scratch | Sort buffers, hash tables, windows | Дозволено обґрунтовано; мінімізувати, вимірювати та описувати |
| Async/parallel state | Реальне suspension, worker scheduling | Лише необхідний стан; вимірювати |
| External | User method, provider, driver, runtime internals | Окремий клас, не гарантувати zero end-to-end без контракту/вимірювання |
| Exceptional | Створення exception | Не є zero-success-path; тестувати окремо |
| Cold initialization | Type init, JIT, singleton, початкова підготовка пулу | Окремі метрики; не включати у твердження warm zero |

Результатний масив невідомої довжини може потребувати тимчасового буфера; повторний прохід заради точного розміру заборонено без доказу repeatability та відсутності змін поведінки. Pool rent може алокувати при cache miss. Не маркувати pooled path як гарантований 0 B у cold case.

### NFR-002. Облік

Для кожного compiled plan формувати allocation classification: `ZeroInfrastructure`, `NecessaryResult`, `NecessaryState`, `NecessaryScratch`, `ExternalUnknown`, `ColdInitialization` (комбінація flags/structured entries). `ExternalUnknown` не означає помилку сам по собі, якщо виклик лежить поза контрактом інфраструктури LINQ; він не дає права заявляти повний zero heap. Якщо непрозорий виклик є частиною самого неперевіреного механізму виконання запиту, потрібна відмова.

### NFR-003. Безпека пам'яті

- Не повертати публічні copyable structs, які володіють pooled arrays та можуть double-return.
- Не повертати borrowed spans/pooled arrays за межі lifetime.
- Не використовувати unbounded stackalloc або stackalloc у необмежених циклах.
- Не залишати посилання/секретні дані в reusable buffers після повернення, відповідно до контракту очищення.
- Кожна оренда має рівно одне повернення навіть при exception/cancellation.
- Ніякого глобального змінюваного стану запиту без ізоляції. Кеші та pools обмежені або мають контрольовану політику retention.
- Unsafe допустимий лише в ізольованих, виміряних, перевірених kernels за окремим review. За замовчуванням — safe C#.

## 7. Семантика та безпека

### NFR-010. Еквівалентність

Зберігати результат, порядок, кількість і момент викликів, exception type, argument validation (зокрема ParamName, де це частина контракту), short circuit, disposal, повторне перебирання, видимі побічні ефекти. Runtime-specific оптимізації BCL враховувати за відповідним TFM та реалізацією. Не вимагати байт-в-байт однакових stack traces, адрес об'єктів або часу роботи — оптимізатор змінює механіку виконання, але повинен зберігати діагностичну трасованість.

Якщо identity, конкретний runtime type або Expression Tree спостерігаються та не можуть бути збережені, відмовитися від трансформації. Не змінювати поведінку валідного C# через нове overload resolution, accessibility, nullable context, checked context або caller-info attributes.

| Випадок | Що перевіряти |
|---|---|
| null / invalid arguments | Тип і момент exception, ParamName |
| Empty / single-element | Default, exception, відсутність зайвого MoveNext |
| Integer overflow | OverflowException у потрібному місці; checked/unchecked context |
| Floating-point | NaN, signed zero, infinities, rounding, порядок редукції за контрактом |
| Sorting | Stable ordering, ThenBy, comparer calls, exceptions |
| Set/group/join | Equality semantics, null keys, duplicates, encounter order |
| Closures | Mutable captured state, shared closure, evaluation order |
| Custom enumerators | GetEnumerator/MoveNext/Current/Dispose, throw paths |
| Collection mutation | Не обходити version checks або snapshot semantics без доказу |
| Infinite/single-use | Short-circuit, відсутність зайвого проходу |
| Provider | Query translation, parameter bindings, серверна поведінка |
| Async/parallel | Cancellation, disposal, exception wrapping, documented ordering |

Підтримка нестандартних, але валідних comparer/iterator implementations не повинна базуватися на припущенні їх purity. Недовизначені або недокументовані ефекти реалізації BCL не перетворювати на обіцянку універсальної тотожності всіх майбутніх версій runtime.

### NFR-011. Стійкість і безпека збірки

Не змінювати оригінальні файли, не залишати частково згенерований compilation, не використовувати production credentials. Build-time plugins є довіреним кодом, як MSBuild tasks/analyzers; їх не завантажувати автоматично з невідомих джерел. Не виконувати arbitrary user lambdas у build. Обмежити ресурси аналізу, depth, кількість спеціалізацій, час роботи та розмір generated code. При перевищенні — діагностика, а не crash або приховане послаблення Strict.

## 8. Інтеграція та діагностика

### FR-050. Звіт збірки

У кожній реальній збірці формувати машинозчитуваний versioned JSON report та коротке MSBuild summary. Звіт містить project, TFM, SDK/runtime profile, mode, query ID, location, original operator signatures, provider, optimization rules, allocation classification, status, причину fallback/error, fingerprint та generated artifact reference. Не включати значення runtime параметрів, секрети або повний вихідний код у default report.

Статуси областей: `Compiled`, `Fallback`, `Error`. Окремо фіксувати повноту inventory/audit. За повного аудиту `Detected = Compiled + Fallback + Error`. Strict success: `Fallback = 0`, `Error = 0`, audit complete. Нуль знайдених запитів не має маскувати непрацюючий analyzer.

### FR-051. Діагностика

| ID | Причина |
|---|---|
| LL1001 | Unsupported operator or overload |
| LL1002 | Semantic equivalence not established |
| LL1003 | Avoidable infrastructure allocation remains |
| LL1004 | Provider capability or version not supported |
| LL1005 | Query/source not statically resolvable |
| LL1006 | Query infrastructure effect/ownership unknown |
| LL1007 | Unsupported dynamic composition |
| LL1008 | Deferred execution or lifetime cannot be preserved |
| LL1009 | Generated code failed semantic validation |
| LL1010 | Query/provider identity or escape not preserved |
| LL1011 | Resource or specialization limit exceeded |
| LL1012 | AOT incompatibility in controlled path |
| LL1013 | Custom extension contract invalid |
| LL9001 | Build integration/compiler failure |
| LL9002 | Final inventory or transformation audit incomplete |
| LL9003 | Unsupported compiler SDK or configuration |

У повідомленні: location, конкретний оператор, причина, по можливості remediation. У Soft звичайні LL1xxx відображаються у звіті та як інформаційні diagnostics; не повинні випадково блокувати build через TreatWarningsAsErrors. LL9xxx з неповним аудитом можуть бути fatal незалежно від режиму. Strict LL1xxx є build errors.

### FR-052. CLI та IDE

Запропоновані команди інструмента `dotnet-linq-lite` після встановлення .NET tool:

```bash
dotnet linq-lite analyze --project src/Sample/Sample.csproj
dotnet linq-lite explain --report obj/linq-lite/report.json --id Q0001
dotnet linq-lite report --report obj/linq-lite/report.json
dotnet linq-lite coverage --report obj/linq-lite/report.json
```

`analyze` не редагує джерела. `explain` читає реальний query ID зі звіту. `coverage` повертає статистику, а не проводить самостійний benchmark. Передбачити JSON та SARIF export, перегляд generated code, `#line`/PDB/SourceLink, design-time diagnostics, підтримку clean/rebuild/incremental builds і CI. Шляхи в прикладі ілюструють майбутній API CLI; пакет ще не існує.

## 9. Вимоги до розширюваності

### FR-060. Custom operators SDK

Публічний версіонований build-time SDK для реєстрації операторів за точним символом/assembly identity. Опис: signature, input/output shape, cardinality, effects, execution phase, streaming/buffering, order, exceptions, ownership, allocation bounds, supported backends, rewrite rules та lowering. Кожне розширення проходить contract validation і має тестовий oracle.

Custom operator, невідомий компілятору, є semantic barrier. Якщо його не потрібно трансформувати, його результат може бути непрозорим джерелом для незалежної області. Якщо він входить у заявлений LINQ pipeline і його не можна скомпілювати, область отримує fallback/error. Не намагатися вгадувати семантику будь-якого extension method за назвою.

### FR-061. Provider SDK

Versioned public contracts для опису capabilities, build-time plan compiler, runtime typed executor, query context, parameter binding, async/streaming, diagnostics та compatibility tests. Не допускати runtime reflection як обов'язкову частину нативного compiled path. Сумісність із стандартним IQueryable зберігати для зовнішніх споживачів.

## 10. Приймання та Definition of Done

### AC-001. Функціональна матриця

| ID | Перевірка | Очікування |
|---|---|---|
| AC-01 | Встановити пакет у звичайний SDK-style проєкт | Soft без змін C# |
| AC-02 | Array.Where.Select.Any / Sum | Compiled, еквівалентний результат, 0 B overhead на success path |
| AC-03 | Непідтримуваний overload | Soft original + report; Strict build error |
| AC-04 | Умовна композиція | Всі статично доведені branches compiled |
| AC-05 | Запит через два методи та окремий проєкт | Fusion або обґрунтована compiled boundary; без зміни ABI |
| AC-06 | Escaping deferred query | Правильний timing, identity contract, повторне перебирання; необхідний стан звітується |
| AC-07 | IQueryable власного провайдера | Precompiled typed plan, без runtime Expression Tree для неescaping статичного шляху |
| AC-08 | Невідомий provider | Soft оригінал; Strict error |
| AC-09 | ORM.Lite та іменовані адаптери | Реальні запити, server semantics, parameters, transactions; заявлена compiled subset |
| AC-10 | Async streaming + cancellation | Правильні результати та DisposeAsync, без прихованого sync-over-async |
| AC-11 | Ordered/unordered PLINQ | Контракт порядку, cancellation, exception aggregation |
| AC-12 | Span/Memory | Lifetime-safe, no-copy для підтримуваних kernels |
| AC-13 | Exception під час pooled processing | Ресурс повертається рівно один раз |
| AC-14 | Strict + query з генератора | Query інвентаризовано і compiled або build error |
| AC-15 | NativeAOT publish | Успішний контрольований шлях, без library-caused AOT warnings |
| AC-16 | Multi-target + clean/incremental/parallel build | Ізольовані artifacts, коректний cache invalidation |
| AC-17 | Custom operator/provider | SDK extension, contract tests та version validation |
| AC-18 | Інфраструктурна помилка/невірний mode | Не можливий хибний Strict success |
| AC-19 | Soft fallback із side effects | Оригінальний запит виконується рівно один раз, без часткової підміни |
| AC-20 | Невідомий query через method group/dynamic path, який виявлено | Діагностика, не мовчазне Strict acceptance |

### AC-002. Релізні gates

- 100% signature inventory для заявлених TFM; для кожного підпису є семантична модель та статус.
- 100% застосовних upstream tests у відповідній матриці. Усі незастосовні/виключені тести описані, а не приховані.
- 0 відомих semantic mismatches, memory-safety дефектів та silent Strict fallbacks.
- Щонайменше 10 млн валідних відтворюваних differential cases за релізний цикл сумарно (запропонований бюджет, не доказ коректності).
- Ціль ≥95% branch coverage для критичного ядра плюс mutation tests; 100% safety-critical rewrite rules мають позитивні та негативні тести.
- 0 необґрунтованих library-caused trim/AOT warnings на заявлених підтримуваних шляхах.
- 0 додаткових heap allocations у зафіксованих zero-allocation kernels після прогріву; cold/parallel/async measurements окремо.
- Детерміновані generated source та plan fingerprints за однакових умов.
- Документація API, limitations, provider compatibility matrix, CLI, diagnostics, architecture decisions, contribution guide, license notices.
- Відтворювані release packages, SBOM, checksums, dependency audit, provenance, regression corpus.
- Усі п'ять сімей execution backends (sync, IQueryable, async, PLINQ, Span/Memory) мають working release tests. Ранній POC однієї сім'ї не є v1.0.

---

# Частина II. Пропозиція реалізації

## 11. Архітектурне рішення

Я пропоную створювати **компілятор областей LINQ-запитів**, а не універсальний граф runtime-ітераторів. На відміну від struct-based approaches, ціль — згенерувати один або кілька прямих спеціалізованих циклів, коли це дозволяє семантика. Для escaping queries — компактний compiled state. Для зовнішніх провайдерів — versioned typed plans.

```mermaid
flowchart TD
  A[MSBuild / Roslyn compilation] --> B[Symbol inventory + CFG / dataflow]
  B --> C[Query region discovery]
  C --> D[Typed Logical Query IR]
  E[Expression tree frontend] --> D
  P[Provider / operator contracts] --> D
  D --> F[Semantic optimizer]
  F --> G[Physical execution plan]
  G --> H[Sync / Span lowering]
  G --> I[Async lowering]
  G --> J[PLINQ lowering]
  G --> K[Provider lowering]
  H --> L[Generated C# / typed plans]
  I --> L
  J --> L
  K --> L
  L --> M[Rebind + validation + final inventory]
  M --> N[SDK compiler / JIT / NativeAOT]
  M --> O[Report + Strict gate]
```

### 11.1. Основні шари

| Layer | Відповідальність | Чого не робить |
|---|---|---|
| BuildHost | Підготовка compilation, інтеграція SDK, артефакти | Не визначає LINQ-семантику |
| Frontend | Symbol resolution, CFG, capture/escape analysis, query discovery | Не виконує user code |
| IR | Типізована логічна та фізична моделі | Не залежить від EF/ORM конкретно |
| Semantics | Правила BCL/provider, effect/ownership model | Не генерує C# |
| Optimizer | Перевірені rewrite passes і планування | Не підміняє невідомий provider |
| Backends | Lowering sync/async/parallel/provider | Не приховує fallback |
| Validator | Незалежні локальні інваріанти, rebinding, inventory audit | Не заявляє формальний доказ довільного C# |
| Runtime | Мінімальні primitives, buffers, typed provider contracts | Не має Roslyn/Reflection.Emit |
| Tooling | Analyzer, CLI, reports, SDK, tests | Не є runtime-залежністю |

## 12. Build pipeline

### 12.1. Чому не достатньо Source Generator або Interceptors

Roslyn source generators є additive-only: вони можуть додати код, але не можуть переписати існуючі syntax trees [R1]. Interceptors, за документацією Roslyn, стабільно підтримуються з .NET 9.0.2xx SDK [R2]; старі документи C# 12 описували preview. Це корисний інструмент заміни конкретних викликів, але не загальне переписування виразів. Аргументи виклику та receiver зазвичай мають бути обчислені до входу в interceptor, тобто interception terminal operator сам по собі не усуває вже створені closures, iterators чи expression nodes. Також не всі мовні конструкції є interceptable call sites.

IL rewriting після компіляції ускладнить збереження semantic model, PDB, trimming, AOT і взаємодію з іншими генераторами. Не використовувати його як основний backend.

**Рекомендація:** повноцінний source-to-source transformation у контрольованому Roslyn compilation; MSBuild/NuGet як інтеграційний механізм. Interceptors можна застосовувати як локальний додатковий backend лише за доведених передумов; не як fallback, що залишає allocation overhead.

### 12.2. Два варіанти хоста, які треба перевірити POC

| Варіант | Перевага | Ризик |
|---|---|---|
| MSBuild pre-CoreCompile rewrite у staging | Природна інтеграція з SDK, стандартний final compiler | До CoreCompile недоступний увесь output сторонніх source generators; подвійний запуск і rebinding можуть змінити їх результат |
| Контрольований Roslyn compiler host | Можна отримати повний compilation після generator driver, замінити syntax trees, виконати final audit та Emit | Потрібно відтворити compiler options, analyzers, resources, reference assemblies, signing, PDB, compiler server/incremental behavior; більша інтеграційна вартість |

Для високої надійності та Strict на generated code рекомендую **другий варіант як кандидат на основний backend**, але остаточно обрати лише після POC. Не форкати Roslyn, якщо публічних API достатньо. Не переписувати `.cs` у робочій директорії. Простіший MSBuild prepass дозволено використовувати тільки там, де фінальний аудит реально покриває всі syntax trees. Звичайний analyzer може забезпечити IDE feedback, але не замінює обов'язковий build gate.

### 12.3. Логічні фази збірки

1. Resolve SDK, TFM, C# options, references, analyzers, source generators, conditional symbols, nullable, path maps, AdditionalFiles, AnalyzerConfigOptions та MSBuild inputs.
2. Створити baseline C# compilation; отримати результат зовнішніх generators контрольованим способом. Зафіксувати inventory усіх джерел.
3. Якщо baseline має compiler errors, віддати оригінальну діагностику; не намагатися «полагодити» невалідний C#.
4. Виявити LINQ regions за exact bound symbols, включно з query comprehensions і статично відстежуваними method groups.
5. Побудувати IR, semantic contracts, allocation model. Для кожної області сформувати candidate або reason.
6. Згенерувати staged C# з гігієнічними іменами та mapping до оригіналу. Перетворення області транзакційне; не публікувати часткову версію.
7. Переприв'язати modified compilation; перевірити types, conversions, accessibility, references, signatures, generated code, diagnostics, public ABI.
8. Аудит generated code та інших генераторів: відсутність неперевірених LINQ paths, повнота inventory, правила Strict. Якщо генератори повторно запускаються, їх output і callsites необхідно повторно валідувати; не припускати, що вони ідентичні.
9. Emit final assembly/reference assembly, PDB та інші артефакти згідно з SDK. Перед emit або до публікації результату застосувати Strict gate. При невдачі не залишати stale «успішну» збірку.
10. Записати report та cache metadata атомарно. У Soft baseline можна використати лише якщо повнота inventory та безпечність відкату підтверджені.

### 12.4. Інкрементальність

Cache key = hash(source contents + generated source fingerprint + effective compiler options + reference/API fingerprints + target runtime semantics profile + generator/analyzer versions + provider/plugin versions + optimizer version + mode + relevant MSBuild inputs). Кешувати результати аналізу й generated artifacts на диску; не кешувати runtime значення.

Ізолювати за project/TFM/configuration/RID та fingerprint; атомарні записи, cancellation, обмеження розміру, invalidation на будь-який semantic input. Build report отримує конкретні версії toolchain; CI повторно перевіряє cache hit. Design-time builds не модифікують sources/outputs.

### 12.5. POC exit gate

Створити окремі smoke projects: standard LINQ, query syntax, custom source generator з LINQ усередині, EF-style interceptor, System.Text.Json source generator, generic/partial types, nullable/checked code, multi-target, project references, embedded resources, signing, SourceLink, NativeAOT. Порівняти стандартну збірку з host build. Не починати масове написання операторів, доки не доведено прозорий шлях трансформації та остаточного Strict audit. Це найбільший технічний ризик проєкту.

## 13. IR і семантичний аналіз

### 13.1. Frontend

Використати Roslyn `Compilation`, `SemanticModel`, `IOperation`, `ControlFlowGraph`, dataflow/capture analysis та symbol identity. Текстовий regex або пошук `.Where` неприпустимий. Для query syntax працювати з переведеними operations та mapping на source. Для runtime Expression Tree приймати лише підтримувані nodes, без їх довільного виконання; обмежити traversal depth та graph size.

Потрібні SSA-подібне представлення локальних значень, def-use chains, region graph, branch joins, alias/escape analysis, method summaries, conservative points-to analysis. Міжпроцедурний аналіз через fixed-point за SCC call graph з deterministic budget; рекурсію та невідомий virtual dispatch позначати Unknown.

### 13.2. Два рівні IR

**Logical IR** описує семантику: Source, Filter, Map, FlatMap, Partition, Sort, Group, Set, Join, Aggregate, Quantifier, Materialize, Branch, Escape, Boundary. Кожен вузол має конкретну operator identity, type, аргументи, evaluation phase, semantic domain.

**Physical IR** визначає execution strategy: IndexedLoop, EnumeratorLoop, AsyncLoop, PartitionedLoop, ScalarKernel, VectorKernel, Buffer, HashIndex, StableSort, TopK, ConditionalPlan, TypedProviderCall, ResultBuilder, CleanupRegion. Відокремити планування від emit C#.

```text
Logical:  Sum<Int32>(Map(x => x*2, Filter(x => x>10, ArraySource)))
Physical: ValidateSource -> IndexedLoop -> Filter -> Map -> CheckedAdd
          -> Return
```

Це ілюстративний scalar lowering; фактичний Sum backend залежить від target-runtime overflow behavior і результатів перевірки.

### 13.3. Семантичний домен

Не зводити всі запити до однієї CLR-семантики. IR має `SemanticDomain` (LINQ-to-Objects, Async, PLINQ, ProviderProfile), і кожна rewrite rule перевіряє домен. SQL NULL, наприклад, не може автоматично трактуватися як C# nullable bool.

| Властивість | Модель |
|---|---|
| Cardinality | Lower/upper bound, exact length, infinite/unknown |
| Evaluation | Eager validation, deferred execution, per-element, terminal |
| Effects | Reads/writes mutable state, I/O, may throw, nondeterministic, unknown |
| Order | Encounter order, stable ordering, unordered, provider-defined |
| Repeatability | Repeatable, single-use, unknown |
| Ownership | Borrowed, owned, escaped, returned, cleanup scope |
| Identity | Unobservable / observed / unknown |
| Numeric semantics | Checked arithmetic, overflow, NaN, rounding, signed zero |
| Lifetime | Stack/local, heap/escape, async suspension, captured state |
| Capability | Supported, unsupported, unknown + provider/version |
| Allocation | Класи з NFR-002, estimate або unknown |

Unknown — верхній консервативний стан, не false і не pure. Наприклад, property getter може викликати I/O або кинути exception. Не вважати getter чистим лише тому, що його синтаксис короткий.

### 13.4. Міжзбіркові metadata

Власні проєкти можуть публікувати versioned sidecar manifest з method summaries, IR exported templates, ABI fingerprint, semantic profiles, effect/escape facts. Споживач перевіряє сумісність версій та fingerprint. Metadata не дозволяє безумовно довіряти невідомому сторонньому методу; build plugins є explicit trust boundary. Публічний ABI не змінювати, для internal fast paths використовувати явні generated helpers.

## 14. Оптимізатор

### 14.1. Pass-based architecture

Кожне правило має ID, застосовні домени, preconditions, transformation, postconditions, allocation/cost impact, тестовий набір і журнал. Не використовувати AI для ухвалення runtime/build-time оптимізацій. Логіка має бути детермінованою та відтворюваною.

| Pass | Обов'язкові передумови / ризики |
|---|---|
| Constant folding | Не пропустити side effects, eager validation, exceptions |
| Loop fusion | Зберегти порядок MoveNext/Current/delegate/Dispose |
| Predicate fusion | Short-circuit і порядок викликів |
| Projection elimination | Лише коли target LINQ semantics дозволяє не обчислювати selector |
| Lambda inlining | Capture, generic conversions, checked context, caller-info |
| Cardinality propagation | Overflow, unknown counts, side effects |
| Direct indexing | Source contract, mutation/version checks, bounds behavior |
| Early exit | Точний момент завершення і disposal |
| Buffer elimination/reuse | Lifetime, aliasing, ownership, exceptions |
| Top-K/partial sorting | Stable order, comparers, comparer invocation contract, exception equivalence |
| Hash-based kernels | Comparer, null keys, duplicates, order |
| SIMD | Pure/effect-safe operations, exact numeric semantics, CPU support |
| Conditional plan | Evaluation order, all reachable branches, budget |
| Interprocedural fusion | Dispatch, accessibility, shared state, ABI, escape |

Не застосовувати автоматично навіть очевидні математичні рівності, наприклад reassociation floating-point, pushdown через provider, або заміну `OrderBy().First()` без аналізу comparer/selector evaluation. Правило повинно враховувати оптимізовані BCL paths; простий iterator reference implementation не завжди достатній oracle.

### 14.2. Планування

Спочатку legality, потім cost. Порівнювати тільки дозволені physical plans. Cost model: число проходів, branches, allocations, copy volume, scratch, cardinality, vector lanes, code size, compile-time budget. На початку — простий детермінований rule-based planner; згодом calibration за benchmark corpus без runtime навчання. Якщо оптимізація не потрібна для усунення overhead, допустимий прямий скомпільований еквівалент без ризикових rewrite rules.

### 14.3. Translation validation

Окремий validator перевіряє, що preconditions існують, типи/домени збігаються, cleanup і lifetime доведені, кожна початкова observable operation збережена або вилучена за дозволеним правилом. Формувати machine-readable proof record (rule ID + facts + source mappings). Це локальний safety audit, а не повний математичний доказ семантичної еквівалентності довільних програм.

## 15. Генерація коду та runtime

### 15.1. Sync lowering

Для nonescaping scalar/streaming queries генерувати прямі цикли, локальні counters/accumulators, direct calls. Не створювати pipeline objects. При generic/interface source зберігати потрібний `GetEnumerator`/`MoveNext`/`Dispose`; за можливості використовувати статично відомий struct enumerator без boxing. Якщо сторонній enumerator сам алокує, це external boundary, не гарантований end-to-end zero.

Приклад вихідного C#:

```csharp
public static bool HasLargeValue(int[] numbers)
{
    return numbers.Where(x => x > 10)
                  .Select(x => x * 2)
                  .Any(x => x > 100);
}
```

Можливий generated equivalent для звичайного unchecked context і конкретного перевіреного ArraySource:

```csharp
public static bool HasLargeValue(int[] numbers)
{
    global::System.ArgumentNullException.ThrowIfNull(numbers, "source");
    for (int i = 0; i < numbers.Length; i++)
    {
        int x = numbers[i];
        if (x <= 10)
            continue;
        int projected = unchecked(x * 2);
        if (projected > 100)
            return true;
    }
    return false;
}
```

Не переносити цей шаблон на довільний checked context, getter або generic source без аналізу. `Sum` потребує окремої перевірки overflow semantics і target runtime fast paths. Для List не використовувати `CollectionsMarshal.AsSpan` там, де це може обійти enumeration/version checks під час observable mutation.

### 15.2. Escaping state

Якщо публічний метод повертає `IEnumerable<T>`, а query потребує deferred state, згенерувати один компактний state carrier на область замість ланцюжка проміжних об'єктів, якщо це еквівалентно. Enumerator може мати окремий необхідний стан для repeatability/concurrency. Не змінювати публічну сигнатуру на ref struct. Якщо `GetType()`, `ReferenceEquals`, `Expression` або зовнішній API вимагає оригінальної representation, compiled replacement має це зберігати або відхилятися.

### 15.3. Буфери

- Fixed small unmanaged buffer: bounded stackalloc, орієнтовний початковий ліміт 1 KiB на kernel (перевірити в CI та врахувати сумарний stack depth).
- Variable scratch: BCL ArrayPool або безпечний власний bounded pool лише за виміряної користі; якщо rent може алокувати, це зазначити.
- Стан ownership локальний; `try/finally` навколо rent/return; повертати лише власний buffer; очистити reference-containing/чутливий діапазон згідно з контрактом.
- Не зберігати borrowed memory у singleton, не використовувати copyable owner struct, не повертати pooled buffer як результат `ToArray()`.
- `ToList`/`ToArray` використовують відому cardinality для точної capacity там, де це не змінює поведінку; інакше single-pass builder.

### 15.4. SIMD

Спочатку BCL `Vector128/256/512<T>` та portable scalar kernels; спеціалізовані intrinsics AVX2, AVX-512, SSE2 і ARM64 AdvSIMD за фактичного виграшу. Використовувати `IsSupported`/hardware dispatch та безпечну обробку tail. Не припускати AVX-512 лише за архітектурою x64.

Кожен SIMD kernel має scalar oracle, negative tests для overflow/NaN/unaligned/tail cases і forced-scalar execution в test harness. Vector reduction, яка змінює спостережувану арифметику, не допускається у жодному режимі. Продуктивність і розмір AOT коду є окремими метриками.

### 15.5. Runtime dependency policy

Core runtime — лише BCL, мінімальні primitives. Compiler, IR, analyzers, MSBuild та CLI не включати до application publish output. Не використовувати `Expression.Compile()`/`Reflection.Emit` як required path. Build-time Roslyn не є runtime-залежністю. Для невідомого runtime expression власний provider може мати документований interpreter лише як окремий явно використаний API, а не fallback з Strict-compiled path. Рекомендація для v1 — не додавати загальний interpreter, доки немає окремої потреби.

## 16. Async та PLINQ

### 16.1. Async backend

.NET 10 має стандартний `System.Linq.AsyncEnumerable` [R3]. Працювати за точними підписами цільового reference assembly; не змішувати його з історичними Ix.NET extension methods.

Для nonescaping pipeline генерувати один terminal async method із fused loop, а не state machine на кожен оператор. Для escaping async stream генерувати спеціалізований async iterator/state carrier, який зберігає deferred execution і незалежність enumerators. Lowering має враховувати початкові validation checks, propagation cancellation tokens, ConfigureAwait contract, sync completion та exceptional completion.

Приклад цільового C#:

```csharp
public static async ValueTask<int> CountActiveAsync(
    IAsyncEnumerable<User> source,
    CancellationToken cancellationToken)
{
    return await source.Where(user => user.IsActive)
                       .CountAsync(cancellationToken);
}
```

Це ілюстративний приклад виклику майбутнього оптимізатора; `User` є доменним типом застосунку. Generated backend не повинен зайво алокувати при синхронному завершенні всіх необхідних операцій, але реальне suspension може потребувати heap state. Важливо зберегти cancellation behavior конкретного оператора; не додавати або видаляти перевірки cancellation без семантичного контракту.

Не розгортати pooled `IValueTaskSource` у першому наближенні: ризики reuse, double-await та races більші за непідтверджений виграш. Розглядати тільки після профілювання та перевірки lifetime.

### 16.2. PLINQ backend

Реалізувати окремий physical planner для explicit parallel pipeline. Початкова стратегія: статичні kernels, які виконуються в межах перевіреного partition/merge executor. Дозволено використовувати BCL scheduling primitives; не вважати виклик незміненого ParallelEnumerable chain скомпільованим запитом.

- Відомі indexable sources: range partitioning, disjoint slices, local accumulators, documented merge behavior.
- Custom sources: контракт partitioning та lifetime; без необґрунтованого одночасного доступу до одного enumerator.
- Ordered queries: order keys і stable merge, якщо цього вимагає PLINQ.
- Unordered queries: не вигадувати додаткову гарантію порядку.
- Cancellation/exception handling: узгоджені із заявленою PLINQ semantics; не губити worker exceptions.
- Не виконувати FP reductions або nonassociative aggregates у довільному порядку, якщо оригінальний контракт цього не дозволяє.

Для кожного PLINQ overload визначити його специфічні обмеження. Не відтворювати недокументовані деталі scheduler як універсальний контракт. Якщо заміна не може зберегти потрібну поведінку, застосувати правила режиму.

## 17. Реалізація IQueryable

### 17.1. Два frontend, спільна типізована модель

1. Compile-time frontend: відомі C# `Queryable` calls аналізувати до створення runtime Expression Trees. Підтримуваний compiled plan містить структуру запиту та типізовані slots параметрів.
2. Expression Tree frontend: аналізувати відомі або надані деревоподібні представлення для інтеграцій, tooling і явно визначених provider APIs. Не вважати runtime traversal zero-allocation build-time execution. Для Strict довільне невідоме дерево не може бути заміною статичного плану.

Структура `Expression` і `Provider` є частиною IQueryable [R4]. Якщо їх читає зовнішній код, compiled path має зберегти контракт (за необхідності через state carrier і ліниве коректне представлення) або відмовитися. Не підміняти provider identity мовчки.

### 17.2. Provider contract

Розділити build-time та runtime пакети. Build-time контракт приймає IR та semantic profile і повертає план або structured rejection. Runtime контракт отримує реальний query context і typed parameter state та виконує вже згенерований план. Не використовувати `object[]` для параметрів у власному zero-overhead path. Не генерувати SQL через string concatenation із runtime user input.

Ілюстративний мінімальний C# контракт для типізованого terminal plan (не остаточний SDK API):

```csharp
namespace Linq.Lite.Contracts;

public interface ICompiledScalarPlan<TContext, TParameters, TResult>
{
    TResult Execute(TContext context, in TParameters parameters);
}

public interface ICompiledAsyncScalarPlan<TContext, TParameters, TResult>
{
    ValueTask<TResult> ExecuteAsync(
        TContext context,
        TParameters parameters,
        CancellationToken cancellationToken);
}
```

`TParameters` може бути типізованою структурою; `TContext` містить той самий provider/connection/transaction context, що й оригінальний запит. Для асинхронного виконання передавати стан за значенням, а не by-ref через suspension. Структурні executor types викликати через constrained generic calls або прямі static methods, щоб не створювати boxing. Для streaming та матеріалізованих результатів потрібні окремі typed contracts; не зводити їх до `object`.

### 17.3. Parameterization і deferred semantics

Для змінюваного captured parameter не фіксувати значення під час build чи при створенні query, якщо провайдер читає його під час execution. Визначити момент binding відповідно до provider profile. Зберігати типи, nullability, size/precision, conversion та parameter identity. Plan fingerprint не повинен включати значення runtime parameters або секрети.

### 17.4. Інтеграція з ORM.Lite

Рекомендований напрям залежностей:

```text
Linq.Lite.Contracts          <- ORM.Lite runtime adapter
Linq.Lite.Compiler.SDK       <- ORM.Lite build-time adapter
Linq.Lite IR / semantics    <- Linq.Lite.Compiler
ORM.Lite SQL dialect / execution <- ORM.Lite own implementation
```

Linq.Lite надає query analysis і стабільний logical plan contract. ORM.Lite відповідає за SQL translation, dialect, mapping, database execution, transaction context та materialization. Не переносити ORM-specific concerns у універсальне IR. Перед реалізацією перевірити фактичні API і версії ORM.Lite; репозиторій у рамках підготовки цього документа не аудитовано.

### 17.5. EF Core, LINQ to DB, MongoDB

Побудувати version-specific adapters тільки на документованих API або явно версіонованому provider extension contract. EF має compiled queries та build-time precompilation, але офіційна документація NativeAOT/precompiled queries описує істотні обмеження [R5]. Не прирівнювати `EF.CompileQuery()` до повноцінної build-time компіляції; не заявляти, що він усуває всі EF allocations. Не обходити global filters/tracking/identity resolution через власне виконання raw SQL.

Для кожного адаптера перший POC має перевірити, що статичний план може реально виконуватися без повторної побудови оригінальної LINQ-інфраструктури. За відсутності безпечного API вимога v1 блокується до створення підтримуваного контракту. Soft залишається сумісним з оригінальним запитом; Strict не пропускає невідомий provider.

### 17.6. In-memory provider

Власний `IQueryProvider` реалізує необхідні стандартні `CreateQuery`/`Execute` та `IQueryable<T>` contracts. Для підтримуваних статичних запитів generated path використовує прямі compiled methods. Для escaping provider query стан потрібний лише там, де вимагається стандартна representation. Не обіцяти нульовий heap для довільного `CreateQuery(Expression)` із runtime-деревом. Не вбудовувати неперевірений runtime compiler для маскування нестачі підтримки.

## 18. SDK розширень

### 18.1. Реєстрація

Build-time extension package постачає manifest і compiler plugin, явно підключений до проєкту. Manifest пов'язує assembly/version identity та точний method signature із descriptor. Плагін має підтримувати конкретну версію Compiler SDK; несовпадіння version/capabilities — structured rejection. Ніякого автоматичного завантаження кодів з мережі під час збірки.

### 18.2. Валідація

Опис операторів має бути декларативним де можливо: source/selector/result types, streaming, cardinality, effects, ownership, rewrite constraints. Плагін може пропонувати lowering, але не може самостійно маркувати неперевірений шлях як compiled. Core validator перевіряє типи, lifetime, domain, coverage та contract assertions. Зовнішня довірена реалізація повинна мати reference semantics та окремі contract tests; validator не є sandbox і не гарантує коректність довільного зловмисного plugin code.

### 18.3. Стабільність

Версіонувати public SDK окремо від внутрішнього optimizer IR. Не експортувати mutable внутрішні structures. Публічний DTO/contract повинен мати documented versioning, feature negotiation, explicit unknown values і deterministic serialization. Перший reference extension: простий streaming custom operator з positive/negative semantic tests; перший reference provider: Linq.Lite InMemory та окрема ORM.Lite інтеграція.

## 19. Структура репозиторію

```text
linq.lite/
├── src/
│   ├── Linq.Lite/                   # NuGet entry / build targets
│   ├── Linq.Lite.Contracts/         # мінімальні runtime provider contracts
│   ├── Linq.Lite.Runtime/           # kernels, state, resource primitives
│   ├── Linq.Lite.Compiler/          # orchestration, semantic frontend
│   ├── Linq.Lite.Compiler.SDK/      # versioned build-time extension contracts
│   ├── Linq.Lite.IR/                # logical / physical IR, effects
│   ├── Linq.Lite.Optimizer/         # passes and planning
│   ├── Linq.Lite.CodeGen/           # typed C# lowering and validation
│   ├── Linq.Lite.Build/             # MSBuild and compiler host integration
│   ├── Linq.Lite.Analyzers/         # IDE diagnostics
│   ├── Linq.Lite.Cli/               # dotnet tool
│   ├── Linq.Lite.Providers.InMemory/
│   ├── Linq.Lite.Providers.OrmLite/
│   ├── Linq.Lite.Providers.EFCore/
│   ├── Linq.Lite.Providers.LinqToDB/
│   └── Linq.Lite.Providers.MongoDB/
├── tests/
│   ├── Unit/
│   ├── UpstreamCompatibility/
│   ├── Differential/
│   ├── PropertyBased/
│   ├── Fuzzing/
│   ├── MemorySafety/
│   ├── CompilerIntegration/
│   ├── ProviderContracts/
│   ├── ProviderIntegration/
│   ├── Async/
│   ├── Parallel/
│   ├── NativeAot/
│   └── RegressionCorpus/
├── benchmarks/
│   ├── SystemLinq/
│   ├── Handwritten/
│   ├── ZLinq/
│   ├── OtherCompilers/
│   ├── Allocation/
│   └── BuildAndAot/
├── samples/
│   ├── Soft/
│   ├── Strict/
│   ├── Queryable/
│   ├── AsyncParallel/
│   └── CustomExtensions/
├── docs/
│   ├── specification.md
│   ├── architecture.md
│   ├── diagnostics.md
│   ├── provider-matrix.md
│   ├── allocation-contract.md
│   └── adr/
├── eng/
│   ├── manifests/
│   ├── scripts/
│   └── toolchain/
├── .github/workflows/
├── Directory.Build.props
├── Directory.Packages.props
├── global.json
├── Linq.Lite.slnx
├── LICENSE
├── THIRD-PARTY-NOTICES
└── README.md
```

Логічні модулі можна початково зібрати в меншу кількість projects, якщо це спростить build. Залежності тільки в один бік: frontend/optimizer/codegen залежать від IR/contracts; runtime не залежить від compiler; provider adapters не є залежностями ядра. Не створювати окремі пакети лише заради формальної модульності, але не змішувати build-time та runtime assets.

## 20. Тестова інфраструктура

### 20.1. Differential oracle

Базовий сценарій генерується як два незалежні C# projects або два варіанти compilation: один зі стандартним LINQ без Linq.Lite, інший з Linq.Lite. Обидва запускаються на однаковому runtime profile, з однаково сформованими, але **незалежними** джерелами та state. Не виконувати production query двічі автоматично.

Порівнювати:

- результат, порядок, кількість елементів, числові edge cases;
- exception type, ParamName, phase (build/query construction/iteration/terminal/disposal), де застосовно;
- trace спостережуваних `GetEnumerator`, `MoveNext`, `Current`, `Dispose`, callbacks, mutation, comparer calls;
- identity/escape semantics там, де вони входять до контракту;
- database operations count, bindings, result semantics, context/tracking у provider integration;
- cancellation, cleanup, concurrency і contract-defined PLINQ outcomes.

Недетерміновані операції (наприклад Shuffle або unordered parallel outputs) перевіряти за їхнім контрактом, а не вимагати випадково однакової перестановки. Для floating-point використовувати правила конкретної операції, не універсальний epsilon, який приховує порушення.

### 20.2. Upstream tests і manifest

Використати тести [dotnet/runtime](https://github.com/dotnet/runtime) для відповідних TFM, із фіксацією commit/version та виконанням ліцензійних умов. Не імпортувати тести неконтрольовано з `main`. Генерувати каталог operator signatures з reference assemblies на build/test, не через runtime reflection у production. CI порівнює manifest і API: новий або змінений overload без descriptor призводить до провалу тесту.

### 20.3. Fuzzing і property-based

Генерувати валідні типізовані C# query graphs/regions, а не випадковий текст. Комбінації типів, comparers, numeric boundaries, custom sources, nested operators, generic methods, closures, mutation, empty/large/infinite sources, branching, deferred enumeration. Для кожного failure зберігати seed, SDK, runtime, minimized reproducer, original/generated source, trace та rule IDs. Shrinking має зберігати умову, яка викликала mismatch.

Запропонований стек: xUnit, FsCheck або власний typed generator, BenchmarkDotNet. Runtime ядро не залежить від цих бібліотек. PR pipeline: коротка детермінована вибірка; nightly: масштабний fuzzing; release: повний узгоджений corpus і накопичений бюджет ≥10 млн cases. Failing seed додається до постійного regression corpus.

### 20.4. Негативні тести компілятора

Для кожної rewrite rule перевіряти не тільки випадки, де вона застосовується, але й випадки, де вона **не має права застосовуватися**. Окремі fixtures для Soft та Strict; перевіряти і diagnostics, і exit code, і final report. Тестувати stale reports, cache corruption, generator ordering, concurrent builds, SDK mismatch, exception у plugin, cancellation build, неповний inventory та спроби вимкнути analyzer diagnostics.

### 20.5. Memory safety та concurrency

Instrumented pool: рахувати rents/returns, double return, leaks, cleanup after throw/cancellation, buffer aliasing. Stress concurrent enumerations, GC pressure, thread switching, async continuation. Для unsafe kernels — boundary/unaligned/overflow/tail tests, платформи з різними ISA, native sanitizers для будь-якого зовнішнього native component (якщо він з'явиться); не припускати, що звичайний .NET test автоматично є memory sanitizer.

### 20.6. CI matrix

| Вісь | Значення |
|---|---|
| OS | Windows, Linux, macOS |
| CPU | x64, ARM64 |
| Runtime | net10.0, інші явно підтримані TFM |
| Compilation | Debug, Release, JIT, trimming, NativeAOT |
| Mode | Soft, Strict |
| ISA | scalar forced; доступні AVX2/AVX-512/AdvSIMD на відповідних runners |
| Providers | конкретні package/backend versions, disposable local containers для БД |
| Build | clean, incremental, parallel projects, multi-target, cache hit/miss |

Не всі комбінації OS/CPU/AOT підтримуються однаково; опублікувати конкретну матрицю. Використовувати реальні ARM64 runners для performance claims, а не лише emulation. Бенчмарки не виконувати як суворий speed gate на неконтрольованих shared runners.

## 21. Продуктивність і вимірювання

### 21.1. Еталони

Порівнювати із System.Linq на тому самому runtime, із оптимізованим ручним C#, із ZLinq та іншими доступними LINQ compilers за сумісних семантик. Не порівнювати різні типи джерел, неоднакові результати або різні allocation contracts. Окремо JIT tiered compilation/PGO, NativeAOT, cold та steady state.

| Сценарій | Початкова інженерна ціль |
|---|---|
| Array, fused Where/Select/Any/Count | 0 B overhead; ≥95% throughput ручного C# |
| Array, numeric reductions | 0 B overhead; близько до ручного scalar/SIMD за однакової семантики |
| Known-size materialization | Не більше необхідного result storage та обґрунтованого scratch |
| Unknown-size materialization | Один прохід, мінімізовані copies/temporary buffers |
| Deferred escaping query | Мінімально необхідний object state |
| IQueryable власного provider | 0 runtime expression nodes/plan objects у підтриманому неescaping compiled path |
| Async | 0 зайвої infrastructure allocation для sync-completion path; окремо real suspension |
| PLINQ | Не гірша семантика, мінімальні необхідні scheduling/partition allocations |

Цілі не є результатами проведених бенчмарків. Значення 95% — відношення throughput compiled до handwritten, а не універсальна гарантія для всіх запитів.

### 21.2. Матриця даних

Розміри: 0, 1, 10, 100, 1 000, 100 000, 1 000 000+ (за доцільності); selectivity 0%, 1%, 10%, 50%, 100%; sorted/random/adversarial; reference/value types; cheap/expensive predicates; nested and escaping queries; finite and controlled infinite sources. Вимірювати latency, throughput, allocations, collections GC, peak/retained memory, buffer rents, native memory, binary size, startup та build overhead.

Для швидких sync kernels використовувати `GC.GetAllocatedBytesForCurrentThread()` на warm path та BenchmarkDotNet MemoryDiagnoser. Для async/parallel — process-wide/event-based вимірювання або ізольований harness, оскільки thread-local counter пропустить інші threads. Окремо вимірювати cold start і pool misses. Не округлювати позитивну allocation до «0 B».

### 21.3. Regression gates

Після формування baseline: запропонований поріг 5% регресії throughput для стабільного dedicated runner з повторним вимірюванням, 0 B tolerance для zero-allocation kernels, окремі бюджети для build time і AOT binary size. Порогові значення вважати інженерною пропозицією, затвердити після POC і врахування статистичної похибки.

## 22. План реалізації

Порядок етапів — залежності, а не обіцянка випуску спрощеного продукту без IQueryable/async/PLINQ. Усі ці компоненти залишаються частиною v1.0. Із самого початку створити мінімальні walking skeletons усіх backend, щоб не проєктувати IR лише під sync arrays.

| Етап | Задача | Результат / exit gate |
|---|---|---|
| P0 | Repository, toolchain, ADR, baseline tests; POC transparent compiler host та source-generator coexistence | Прозора трансформація whole query, final Strict audit, original files untouched |
| P1 | Versioned API inventory, semantic model, IR, optimizer/validator, differential harness | Відомі signatures, контроль Unknown, відтворювані tests |
| P2 | Walking skeleton: sync, IQueryable InMemory, async, PLINQ, Span/Memory | По одному реальному compiled pipeline на backend, перевірена модель IR |
| P3 | Provider SDK та ORM.Lite POC; feasibility POC EF/LINQ to DB/MongoDB паралельно | Typed plans, реальні provider contracts, явні blockers |
| P4 | Sync operator families: streaming, aggregation, partitioning, materialization, ordering, sets, joins | Покриття manifest, semantic tests, zero-overhead kernels |
| P5 | CFG, branches, closures, escaping, interprocedural та cross-project summaries | Dynamic composition tests, deferred lifetime, ABI preserved |
| P6 | Розширення async/PLINQ/Span і provider adapters до повної заявленої матриці | Реальні compiled scenarios кожної сім'ї, integration tests |
| P7 | SIMD, allocation optimization, bounded scratch, cost model, AOT size | Scalar/SIMD equivalence, allocation and performance baselines |
| P8 | Custom operator SDK, CLI, SARIF, IDE, reports, packaging | Версіоновані extension contracts, diagnostics, documentation |
| P9 | Security review, compatibility audit, fuzzing, cross-platform AOT, release CI | Усі AC та NFR gates, відсутність відомих critical defects |

### 22.1. Перший конкретний POC

Реалізувати невеликий C# solution із двома проєктами: compiler host experiment та fixture application. Fixture має один стандартний array query і той самий query у коді іншого source generator. Виконати baseline build та optimized build у Soft/Strict, порівняти результат, allocation, IL або generated code, PDB mapping та final report. Додати навмисно непідтримуваний IQueryable provider; Strict має завершувати build з ненульовим кодом, Soft — зберігати оригінальний код. Паралельно підтвердити мінімальний власний provider typed-plan path, без runtime Expression Tree creation.

POC не має ставити за мету швидкість усіх операторів. Його мета — довести фундамент: без змін C# source, без алокацій інфраструктури у простому сценарії, з повним і надійним Strict gate.

### 22.2. Definition of Done для окремої задачі

Кожна зміна містить: requirement/ADR reference, implementation, позитивні/негативні semantic tests, allocation classification, compatibility notes, deterministic report, regression test за потреби, review ризиків. Якщо змінено provider profile, оновити version matrix; якщо змінено optimizer rule, додати preconditions і negative tests. Не закривати задачу лише за проходженням happy-path unit test.

## 23. Ризики й архітектурні рішення

| Ризик | Вплив | Рішення / перевірка |
|---|---|---|
| Прозора інтеграція Roslyn із source generators | Критичний | P0 gate; full compilation audit, перевірка generators/interceptors, SDK integration |
| Strict помилково пропускає невідомий LINQ | Критичний | Exact inventory, final gate, незалежні negative tests |
| Несумісність стороннього provider | Критичний | Ранні adapter POC, versioned capabilities, no fallback у Strict |
| Некоректні rewrite rules | Критичний | Conservative effect analysis, target-runtime oracle, differential/fuzzing |
| Абсолютний zero heap неможливий для public ABI | Високий | Явна allocation classification, necessary state/result exceptions |
| Підміна heap retention на «0 B» | Високий | Cold/retained memory measurements, bounded pools, allocation audit |
| AOT code explosion | Високий | Specialization budgets, shared helpers, binary size gates |
| Async cancellation / PLINQ divergence | Високий | Окремі backends, contract-aware differential tests, early skeletons |
| Новий SDK змінює BCL behavior | Високий | Pin toolchain, runtime profile, version manifest, CI matrix |
| Plugin claims не підтверджені | Високий | Explicit trust boundary, version validation, contract tests |
| Витік runtime values у reports | Середній | Структурні fingerprints, не логувати parameters/secrets |
| Надмірний build time | Високий | Incremental cache, budgets, вимірювання build overhead |

### 23.1. Рішення, які вже є вимогами

- Soft/Strict — рівно два режими, однакові правила оптимізації.
- Немає прихованого fallback у Strict.
- IQueryable, async та PLINQ з першого повного релізу; весь стандартний API інвентаризований.
- Zero unnecessary allocations, безпечна пам'ять, compile-time first, NativeAOT.
- SDK для operators/providers, динамічна композиція та міжпроцедурний аналіз.

### 23.2. Рекомендовані ADR до фіксації в репозиторії

| ADR | Рекомендований вибір | Статус |
|---|---|---|
| ADR-001 | Whole-region source transformation, не terminal interception | Запропоновано; POC |
| ADR-002 | Roslyn host із повним final compilation audit | Запропоновано; POC |
| ADR-003 | Logical + Physical IR, domain-specific semantics | Запропоновано |
| ADR-004 | Necessary allocations явно дозволені та звітуються | Формалізація узгодженої мети |
| ADR-005 | Typed provider plans, окремі versioned adapters | Запропоновано |
| ADR-006 | Local translation validation + differential tests | Запропоновано |
| ADR-007 | Safe C# first, isolated SIMD/unsafe | Запропоновано |
| ADR-008 | MIT, net10.0 baseline, zero third-party core runtime deps | Запропоновано |
| ADR-009 | Atomic query-region transformations, Soft rollback / Strict reject | Запропонована конкретизація режимів |
| ADR-010 | Build-time extension trust boundary та API inventory | Запропоновано |

### 23.3. Межі гарантій цього документа

Це план, а не готова бібліотека. Не компілювали POC, не вимірювали performance, не перевіряли реальні версії API ORM.Lite та всіх сторонніх провайдерів. Тому головні блокери — feasibility повного compiler-host integration та безпечних precompiled provider paths. Не можна називати повне покриття API, zero heap або AOT доведеними до проходження приймальних тестів. Критерії coverage/fuzzing/throughput не замінюють формального доказу коректності. Обрані назви пакетів, ліміти, CLI, числові gates та структура репозиторію — інженерні пропозиції, а не незмінні вимоги користувача.

## 24. Технічні джерела

Джерела для перевірки механізмів і контрактів; при розробці зафіксувати конкретні версії SDK, runtime commits та provider packages.

- **[R1] Roslyn Incremental Generators Cookbook:** [офіційна документація репозиторію](https://github.com/dotnet/roslyn/blob/main/docs/features/incremental-generators.cookbook.md). Пояснює additive-only природу source generators.
- **[R2] Roslyn Interceptors:** [feature specification](https://github.com/dotnet/roslyn/blob/main/docs/features/interceptors.md). Механізм, обмеження і підтримка сучасних SDK.
- **[R3] .NET 10 AsyncEnumerable:** [Microsoft Learn — compatibility note](https://learn.microsoft.com/dotnet/core/compatibility/core-libraries/10.0/asyncenumerable). Стандартний async LINQ і сумісність з попередніми пакетами.
- **[R4] IQueryProvider.CreateQuery:** [Microsoft Learn — .NET 10 API](https://learn.microsoft.com/en-us/dotnet/api/system.linq.iqueryprovider.createquery?view=net-10.0). Контракт створення query за Expression.
- **[R5] EF Core NativeAOT and precompiled queries:** [Microsoft Learn](https://learn.microsoft.com/en-us/ef/core/performance/nativeaot-and-precompiled-queries). Обмеження та особливості provider-specific precompilation.
- **[R6] NativeAOT deployment:** [Microsoft Learn](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/). Обмеження dynamic code generation, trimming і generics.
- **[R7] MSBuild generated files:** [Microsoft Learn](https://learn.microsoft.com/en-us/visualstudio/msbuild/customize-builds-for-generated-files). Інтеграція generated files у build pipeline.
- **[R8] dotnet/runtime:** [вихідний код та upstream tests](https://github.com/dotnet/runtime). Еталон для версіонованої перевірки LINQ-to-Objects та суміжних API.
- **[R9] ZLinq:** [Cysharp/ZLinq](https://github.com/Cysharp/ZLinq). Альтернативна архітектура та benchmark comparator; не фундамент Linq.Lite.
- **[R10] Початкова стаття:** [Habr](https://habr.com/ru/companies/otus/articles/915662/). Вихідна ідея обговорення.

---

## Рекомендація

Починати з compiler host та незалежного semantic/differential harness, а не з написання сотень LINQ-операторів. З першого дня мати мінімальні робочі backend для IEnumerable, IQueryable, AsyncEnumerable, PLINQ та Span. Власний provider SDK і ORM.Lite інтеграція повинні бути частиною основної архітектури, а не пізнім доповненням. Найважливіша властивість продукту — можливість довіряти успішній Strict-збірці: кожен контрольований запит дійсно скомпільовано, а не просто приховано виконано через оригінальний LINQ.
