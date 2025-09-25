using System.Collections;
using System.Collections.Generic;
using UnityEngine;

//它是什么？	一个附加在动画状态上的状态机行为脚本 (StateMachineBehaviour)。
//它做什么？	在其所附加的动画状态退出时，通知 PlayerAttack 脚本重置攻击状态，以避免因动画中断而卡住。
//在哪里挂载？	在 Animator Controller 中，选中攻击动画状态，然后在 Inspector 窗口点击 Add Behaviour 来添加。

public class AttackStateExitBehaviour : StateMachineBehaviour
{
    // OnStateExit is called when a transition ends and the state machine finishes evaluating this state
    override public void OnStateExit(Animator animator, AnimatorStateInfo stateInfo, int layerIndex)
    {
        // 无论如何退出攻击状态，都通知 PlayerAttack 脚本重置状态
        // 这种方法比动画事件更健壮，因为它能处理中断
        PlayerAttack playerAttack = animator.GetComponent<PlayerAttack>();
        if (playerAttack != null)
        {
            playerAttack.AttackFinished(); // 我们复用之前的函数名
        }
    }
}
