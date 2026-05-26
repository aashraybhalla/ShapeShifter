using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[CreateAssetMenu(fileName = "InputReader", menuName = "Game/InputReader")]
public class InputReader : ScriptableObject, GameInput.IGameplayActions, GameInput.IUIActions
{
    private GameInput gameInput;
    private CustomLogger logger;

    private void OnEnable()
    {
        if (logger == null)
        {
            logger = Resources.Load<CustomLogger>("Logger");
        }

        if (gameInput == null)
        {
            gameInput = new GameInput();

            gameInput.Gameplay.SetCallbacks(this);
            gameInput.UI.SetCallbacks(this);
        }
    }

    public void SetGameplay()
    {
        gameInput.Gameplay.Enable();
        gameInput.UI.Disable();
        logger.Info(LogCategories.Input, "Gameplay Input Map Enabled");
    }

    public void SetUI()
    {
        gameInput.Gameplay.Disable();
        gameInput.UI.Enable();
        logger.Info(LogCategories.Input, "UI Input Map Enabled");
    }

    public event Action<Vector2> MoveEvent;

    public event Action<bool> JumpDownEvent;
    public event Action<bool> JumpHeldEvent;

    public event Action<bool> DashEvent;
    public event Action<int> ShapeSwitchEvent;
    public event Action<ShapeType> SelectShapeEvent;

    public event Action PauseEvent;
    public event Action ResumeEvent;

    public void OnMove(InputAction.CallbackContext context)
    {
        MoveEvent?.Invoke(context.ReadValue<Vector2>());
        logger.Info(LogCategories.Input, "Move Input : " + context.ReadValue<Vector2>());
    }

    public void OnJump(InputAction.CallbackContext context)
    {
        if (gameInput.Gameplay.Jump.WasPressedThisFrame())
        {
            logger.Info(LogCategories.Input, "Jump Pressed : " + gameInput.Gameplay.Jump.WasPressedThisFrame());
        }

        if (gameInput.Gameplay.Jump.IsPressed())
        {
            logger.Info(LogCategories.Input, "Jump Held : " + gameInput.Gameplay.Jump.IsPressed());
        }

        JumpDownEvent?.Invoke(gameInput.Gameplay.Jump.WasPressedThisFrame());
        JumpHeldEvent?.Invoke(gameInput.Gameplay.Jump.IsPressed());
    }


    public void OnDash(InputAction.CallbackContext context)
    {
        if (gameInput.Gameplay.Dash.WasPressedThisFrame())
        {
            logger.Info(LogCategories.Input, "Dash Pressed : " + gameInput.Gameplay.Dash.WasPressedThisFrame());
        }

        DashEvent?.Invoke(gameInput.Gameplay.Dash.WasPressedThisFrame());
    }

    public void OnShapeSwitch(InputAction.CallbackContext context)
    {
        gameInput.Gameplay.ShapeSwitch.started += ctx =>
        {
            logger.Info(LogCategories.Input, "Shape Switch Pressed");
            ShapeSwitchEvent?.Invoke(1);
        };
    }

    public void OnNextShape(InputAction.CallbackContext context)
    {
        gameInput.Gameplay.NextShape.started += ctx =>
        {
            logger.Info(LogCategories.Input,
                "Next Shape Pressed ");

            ShapeSwitchEvent?.Invoke(1);
        };
    }

    public void OnPreviousShape(InputAction.CallbackContext context)
    {
        gameInput.Gameplay.PreviousShape.started += ctx =>
        {
            logger.Info(LogCategories.Input,
                "Previous Shape Pressed  ");

            ShapeSwitchEvent?.Invoke(-1);
        };
    }

    public void OnSelectCircle(InputAction.CallbackContext context)
    {
        gameInput.Gameplay.SelectCircle.started += ctx =>
        {
            logger.Info(LogCategories.Input, "Select Circle Pressed");
            SelectShapeEvent?.Invoke(ShapeType.Circle);
        };
    }

    public void OnSelectSquare(InputAction.CallbackContext context)
    {
        gameInput.Gameplay.SelectSquare.started += ctx =>
        {
            logger.Info(LogCategories.Input, "Select Square Pressed");
            SelectShapeEvent?.Invoke(ShapeType.Square);
        };
    }

    public void OnSelectTriangle(InputAction.CallbackContext context)
    {
        gameInput.Gameplay.SelectTriangle.started += ctx =>
        {
            logger.Info(LogCategories.Input, "Select Triangle Pressed");
            SelectShapeEvent?.Invoke(ShapeType.Triangle);
        };
    }

    public void OnPause(InputAction.CallbackContext context)
    {
        switch (context.phase)
        {
            case InputActionPhase.Performed:

                PauseEvent?.Invoke();
                SetUI();
                break;
        }
    }

    public void OnResume(InputAction.CallbackContext context)
    {
        switch (context.phase)
        {
            case InputActionPhase.Performed:
                ResumeEvent?.Invoke();
                SetGameplay();
                break;
        }
    }

    public void DisableInput()
    {
        logger.Info(LogCategories.Input, "Input Disabled");
        gameInput.Disable();
    }

    public void EnableInput()
    {
        logger.Info(LogCategories.Input, "Input Enabled");
        gameInput.Enable();
    }
}