
// Get game elements
const player = document.getElementById("player");
const game = document.getElementById("game");
const platforms = document.querySelectorAll(".platform");
const finish = document.getElementById("finish");
const egg = document.getElementById("egg");
const message = document.getElementById("message");

// Player position
let x = 30;
let y = 15;

// Movement settings
let speed = 3;
let velocityY = 0;
let gravity = 0.4;
let jumpPower = 5;

// Player state
let grounded = true;
let doubleJumpUsed = false;
let gameFinished = false;
let respawnCount = 0;
let keys = {};
let pressed = {};

// Game timer
const startTime = Date.now();

// Mutations
let mutations = {
    grasshopper: false,
    ant: false,
    wings: false,
    spider: false,
    egg: false
};

// Cooldown times in milliseconds
const cooldowns = {
    grasshopper: 2000,
    ant: 5000,
    wings: 2000,
    spider: 5000,
    egg: 20000
};

// Last ability use
let lastUsed = {
    grasshopper: -Infinity,
    ant: -Infinity,
    wings: -Infinity,
    spider: -Infinity,
    egg: -Infinity
};

// Temporary abilities
let speedBoostUntil = 0;
let wallClimbUntil = 0;

// Egg position
let eggPlaced = false;
let eggX = 0;
let eggY = 0;

// Bug information
const bugs = [
    {
        id: "grasshopper",
        mutation: "grasshopper",
        name: "Long Jump"
    },
    {
        id: "ant",
        mutation: "ant",
        name: "Speed Boost"
    },
    {
        id: "butterfly",
        mutation: "wings",
        name: "Double Jump"
    },
    {
        id: "spider",
        mutation: "spider",
        name: "Wall Climb"
    },
    {
        id: "goldenLarva",
        mutation: "egg",
        name: "Respawn Egg"
    }
];

// Detect key presses
document.addEventListener("keydown", (event) => {

    if (!keys[event.code]) {
        pressed[event.code] = true;
    }

    keys[event.code] = true;

    if (event.code === "Space") {
        event.preventDefault();
    }
});

// Detect key releases
document.addEventListener("keyup", (event) => {
    keys[event.code] = false;
});

// Reset keys when leaving the window
window.addEventListener("blur", () => {
    keys = {};
    pressed = {};
});

// Check if objects are touching
function isTouching(a, b) {

    const r1 = a.getBoundingClientRect();
    const r2 = b.getBoundingClientRect();

    return (
        r1.left < r2.right &&
        r1.right > r2.left &&
        r1.top < r2.bottom &&
        r1.bottom > r2.top
    );
}

// Check ability cooldown
function abilityReady(ability) {

    return (
        Date.now() - lastUsed[ability] >= cooldowns[ability]
    );
}

// Get remaining cooldown
function remainingCooldown(ability) {

    return Math.max(
        0,
        cooldowns[ability] -
        (Date.now() - lastUsed[ability])
    );
}

// Collect bugs
function collectBugs() {

    bugs.forEach((bug) => {

        const element = document.getElementById(bug.id);

        if (
            !mutations[bug.mutation] &&
            isTouching(player, element)
        ) {

            mutations[bug.mutation] = true;

            element.style.display = "none";

            message.textContent =
                "Unlocked: " + bug.name;
        }
    });
}

// Update one ability card
function updateAbility(ability, control) {

    const card = document.getElementById(
        ability + "Ability"
    );

    const status = document.getElementById(
        ability + "Status"
    );

    if (!mutations[ability]) {

        status.textContent = "Locked";
        card.className = "ability";

    } else if (
        ability === "egg" && eggPlaced
    ) {

        status.textContent = "Egg placed";
        card.className = "ability unlocked";

    } else if (
        ability === "ant" &&
        Date.now() < speedBoostUntil
    ) {

        status.textContent = "Speed boost active";
        card.className = "ability unlocked";

    } else if (
        ability === "spider" &&
        Date.now() < wallClimbUntil
    ) {

        status.textContent = "Climb active - Hold W";
        card.className = "ability unlocked";

    } else if (abilityReady(ability)) {

        status.textContent = control + " - Ready";
        card.className = "ability unlocked";

    } else {

        let seconds = Math.ceil(
            remainingCooldown(ability) / 1000
        );

        status.textContent =
            control + " - Cooldown: " + seconds + "s";

        card.className = "ability cooldown";
    }
}

// Update player information
function updateHUD() {

    let mutationCount = Object.values(
        mutations
    ).filter(Boolean).length;

    document.getElementById("mutations").textContent =
        mutationCount + " / 5";

    document.getElementById("timer").textContent =
        Math.floor((Date.now() - startTime) / 1000);

    document.getElementById("respawns").textContent =
        respawnCount;

    updateAbility("grasshopper", "Q");
    updateAbility("ant", "E");
    updateAbility("wings", "SPACE in air");
    updateAbility("spider", "R then W");
    updateAbility("egg", "F");
}

// Respawn player
function respawn() {

    if (eggPlaced) {

        x = eggX;
        y = eggY;

        eggPlaced = false;
        egg.style.display = "none";

        message.textContent = "Respawned at your egg!";

    } else {

        x = 30;
        y = 15;

        message.textContent = "Respawned at the bottom!";
    }

    velocityY = 0;
    grounded = false;
    doubleJumpUsed = false;
    respawnCount++;
}

// Game loop
function update() {

    if (gameFinished) {
        return;
    }

    const now = Date.now();

    // Ant speed boost
    if (
        pressed["KeyE"] &&
        mutations.ant &&
        abilityReady("ant")
    ) {

        speedBoostUntil = now + 2500;
        lastUsed.ant = now;
    }

    // Update movement speed
    if (now < speedBoostUntil) {
        speed = 6;
    } else {
        speed = 3;
    }

    // Move left
    if (keys["KeyA"]) {
        x -= speed;
    }

    // Move right
    if (keys["KeyD"]) {
        x += speed;
    }

    // Keep player inside game
    x = Math.max(
        0,
        Math.min(x, game.clientWidth - player.offsetWidth)
    );

    // Normal hop
    if (pressed["Space"] && grounded) {

        velocityY = jumpPower;
        grounded = false;

    // Butterfly double jump
    } else if (
        pressed["Space"] &&
        !grounded &&
        mutations.wings &&
        !doubleJumpUsed &&
        abilityReady("wings")
    ) {

        velocityY = 10;
        doubleJumpUsed = true;
        lastUsed.wings = now;
    }

    // Grasshopper long jump
    if (
        pressed["KeyQ"] &&
        mutations.grasshopper &&
        grounded &&
        abilityReady("grasshopper")
    ) {

        velocityY = 12;
        grounded = false;
        lastUsed.grasshopper = now;
    }

    // Activate spider ability
    if (
        pressed["KeyR"] &&
        mutations.spider &&
        abilityReady("spider")
    ) {

        wallClimbUntil = now + 2500;
        lastUsed.spider = now;
    }

    // Check if player is near a wall
    let nearWall = (
        x <= 5 ||
        x + player.offsetWidth >= game.clientWidth - 5
    );

    // Save previous position
    let previousY = y;

    // Spider wall climbing
    if (
        now < wallClimbUntil &&
        nearWall &&
        keys["KeyW"]
    ) {

        velocityY = 3;

    } else {

        // Apply gravity
        velocityY -= gravity;
    }

    y += velocityY;
    grounded = false;

    // Check platform collisions
    let landingHeight = -Infinity;

    platforms.forEach((platform) => {

        let platformLeft = platform.offsetLeft;

        let platformRight =
            platformLeft + platform.offsetWidth;

        let platformTop =
            game.clientHeight - platform.offsetTop;

        let playerWidth = player.offsetWidth;

        if (
            velocityY <= 0 &&
            previousY >= platformTop &&
            y <= platformTop &&
            x + playerWidth > platformLeft &&
            x < platformRight
        ) {

            landingHeight = Math.max(
                landingHeight,
                platformTop
            );
        }
    });

    // Land on highest platform
    if (landingHeight !== -Infinity) {

        y = landingHeight;
        velocityY = 0;
        grounded = true;
        doubleJumpUsed = false;
    }

    // Ground collision
    if (y <= 15) {

        y = 15;
        velocityY = 0;
        grounded = true;
        doubleJumpUsed = false;
    }

    // Keep player below the ceiling
    if (y + player.offsetHeight > game.clientHeight) {

        y = game.clientHeight - player.offsetHeight;
        velocityY = Math.min(velocityY, 0);
    }

    // Place respawn egg
    if (
        pressed["KeyF"] &&
        mutations.egg &&
        abilityReady("egg") &&
        !eggPlaced &&
        grounded
    ) {

        eggX = x;
        eggY = y;

        egg.style.left = eggX + "px";
        egg.style.bottom = eggY + "px";
        egg.style.display = "block";

        eggPlaced = true;
        lastUsed.egg = now;

        message.textContent = "Respawn egg placed!";
    }

    // Manual respawn for testing
    if (pressed["KeyT"]) {
        respawn();
    }

    // Update player position
    player.style.left = x + "px";
    player.style.bottom = y + "px";

    // Collect bugs
    collectBugs();

    // Update player information
    updateHUD();

    // Check finish
    if (isTouching(player, finish)) {

        gameFinished = true;

        message.textContent =
            "Congratulations! You reached the top!";

        return;
    }

    // Reset single key presses
    pressed = {};

    // Repeat game loop
    requestAnimationFrame(update);
}

// Start game
update();
