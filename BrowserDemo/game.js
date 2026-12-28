// Get game elements
const player = document.getElementById("player");
const game = document.getElementById("game");
const platforms = document.querySelectorAll(".platform");

// Player position
let x = 30;
let y = 15;

// Movement settings
let speed = 3;
let velocityY = 0;
let gravity = 0.4;
let jumpPower = 10;

// Player state
let grounded = true;
let keys = {};

// Mutation storage
let mutations = {
    grasshopper: false,
    ant: false,
    wings: false,
    spider: false,
    egg: false
};

// Cooldown settings
let lastUsed = 0;
let cooldown = 3000;

// Detect key presses
document.addEventListener("keydown", (event) => {
    keys[event.code] = true;

    if (event.code === "Space") {
        event.preventDefault();
    }
});

// Detect key releases
document.addEventListener("keyup", (event) => {
    keys[event.code] = false;
});

// Check if two objects are touching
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
function abilityReady() {
    return Date.now() - lastUsed >= cooldown;
}

// Game loop
function update() {

    // Move left
    if (keys["KeyA"]) {
        x -= speed;
    }

    // Move right
    if (keys["KeyD"]) {
        x += speed;
    }

    // Keep player inside the game
    x = Math.max(
        0,
        Math.min(x, game.clientWidth - player.offsetWidth)
    );

    // Jump
    if (keys["Space"] && grounded) {
        velocityY = jumpPower;
        grounded = false;
    }

    // Save previous position
    let previousY = y;

    // Apply gravity
    velocityY -= gravity;
    y += velocityY;

    grounded = false;

    // Check platform collisions
    platforms.forEach((platform) => {

        let platformLeft = platform.offsetLeft;
        let platformRight = platformLeft + platform.offsetWidth;

        let platformTop = game.clientHeight - platform.offsetTop;

        let playerWidth = player.offsetWidth;

        // Check if player lands on platform
        if (
            velocityY <= 0 &&
            previousY >= platformTop &&
            y <= platformTop &&
            x + playerWidth > platformLeft &&
            x < platformRight
        ) {
            y = platformTop;
            velocityY = 0;
            grounded = true;
        }
    });

    // Ground collision
    if (y <= 15) {
        y = 15;
        velocityY = 0;
        grounded = true;
    }

    // Update player position
    player.style.left = x + "px";
    player.style.bottom = y + "px";

    // Repeat game loop
    requestAnimationFrame(update);
}

// Start game
update();